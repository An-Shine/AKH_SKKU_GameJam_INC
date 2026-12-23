using System;
using System.Collections.Generic;
using UnityEngine;

// 판매 연출의 동전과 금종이를 480×270 도트 두 장(창 뒤, 창 앞)에 그리기
// 동전과 종이, 별빛 그리기는 pixelfx(MIT, Copyright (c) 2026 Patch, Copyright (c) 2026 Hugo Duprez)를 C#으로 옮긴 것
// 저작권 표시와 허가 조건 전문은 Assets/02_Scripts/View/InGame/SaleEffect.LICENSE.txt
public sealed class SaleEffect
{
    // 도트 하나는 기준 해상도의 4픽셀
    public const int DotSize = 4;
    public const float CountStart = 0.2f;
    public const float Done = 0.75f;
    public const float PanelOut = FlyStart + FlyCount * FlyGap + 0.35f;
    public const float FlyEnd = FlyStart + FlySeconds + FlyCount * FlyGap;
    public const float Duration = Done + 3f;

    // 도감 완성 보너스가 있을 때 원금에서 멈추는 시간과, 보너스까지 오르는 시간을 더한 길이
    public const float BonusPause = 0.3f;
    public const float BonusHold = BonusPause + 0.5f;

    private const int Width = 480;
    private const int Height = 270;
    private const int FlyCount = 20;
    private const float FlyStart = Done + 0.65f;
    private const float FlyGap = 0.045f;
    private const float FlySeconds = 0.5f;
    private const float Step = 1f / 30f;
    private const float Tau = Mathf.PI * 2f;

    // 투명 여백을 뺀 결과 창의 반너비와 반높이
    private const int HalfWidth = 74;
    private const int HalfHeight = 31;

    private static readonly Color32 White = new Color32(255, 255, 255, 255);

    // 어두운 금색부터 흰색까지
    private static readonly Color32[] Gold =
    {
        new Color32(0x4a, 0x24, 0x08, 255), new Color32(0x8a, 0x4a, 0x0c, 255), new Color32(0xc4, 0x7a, 0x10, 255), new Color32(0xed, 0xa3, 0x1a, 255),
        new Color32(0xff, 0xcb, 0x2e, 255), new Color32(0xff, 0xe4, 0x5c, 255), new Color32(0xff, 0xf6, 0xb8, 255), White
    };

    // 종이의 앞면과 뒷면 색
    private static readonly Color32[][] PaperColors =
    {
        new[] { Gold[4], Gold[3] }, new[] { Gold[5], Gold[4] }, new[] { Gold[5], Gold[3] }, new[] { Gold[6], Gold[4] }, new[] { White, Gold[5] }
    };

    private readonly Color32[] _back = new Color32[Width * Height];
    private readonly Color32[] _front = new Color32[Width * Height];
    private readonly List<Coin> _coins = new List<Coin>();
    private readonly List<Paper> _papers = new List<Paper>();
    private readonly List<Star> _stars = new List<Star>();
    private readonly FlyingCoin[] _flying = new FlyingCoin[FlyCount];

    // 지금 그리는 도트 판
    private Color32[] _dots;
    private float _time;
    private float _dueCoins;

    // 터지기 직전에 멈춰 있을 시간과 지금까지 멈춘 시간
    private float _holdSeconds;
    private float _heldSeconds;
    private bool _hasBurst;

    // 결과 창이 없는 화면에서 터뜨리는지 여부
    private bool _isBurstOnly;

    public SaleEffect()
    {
        // 확대해도 흐려지지 않는 도트 텍스처 준비
        BackTexture = NewTexture();
        FrontTexture = NewTexture();
    }

    public Texture2D BackTexture { get; }

    public Texture2D FrontTexture { get; }

    // 판매 시작부터 흐른 시간에서 터지기 직전에 멈춘 시간 빼기
    public static float PhaseTime(float time, float holdSeconds)
    {
        return time < Done ? time : Mathf.Max(Done, time - holdSeconds);
    }

    // 누적 판매에 도착한 동전 비율
    public static float ArrivedRatio(float time)
    {
        return Mathf.Clamp(Mathf.FloorToInt((time - FlyStart - FlySeconds) / FlyGap) + 1, 0, FlyCount) / (float)FlyCount;
    }

    // 동전이 창에서 나갈 때마다 1에서 0으로 줄어드는 세기
    public static float DepartPulse(float time)
    {
        return Pulse(time - FlyStart);
    }

    // 동전이 누적 판매에 닿을 때마다 1에서 0으로 줄어드는 세기
    public static float ArrivePulse(float time)
    {
        return Pulse(time - FlyStart - FlySeconds);
    }

    // target: 창 중심에서 누적 판매까지의 도트 거리 (아래가 +y) / holdSeconds: 터지기 직전에 멈출 시간
    public void Start(Vector2 target, float holdSeconds)
    {
        // 이전 연출 비우기
        _time = 0f;
        _dueCoins = 0f;
        _holdSeconds = holdSeconds;
        _heldSeconds = 0f;
        _hasBurst = false;
        _isBurstOnly = false;
        _coins.Clear();
        _papers.Clear();
        _stars.Clear();

        // 날아갈 동전의 출발점과 휘는 점, 도착점 정하기
        for (int i = 0; i < FlyCount; i++)
        {
            _flying[i] = new FlyingCoin
            {
                StartTime = FlyStart + i * FlyGap,
                From = new Vector2(Range(-55f, 55f), Range(-18f, 15f)),
                Bend = new Vector2(target.x * 0.32f + Range(-26f, 26f), target.y - 12f + Range(-22f, 40f)),
                To = target + new Vector2(Range(-24f, 24f), Range(-3f, 4f)),
                Radius = CoinRadius(),
                Phase = Range(0f, Tau),
                Spin = Range(12f, 20f)
            };
        }

        Draw();
    }

    // 쏟아지거나 날아가는 동전 없이 터지는 순간부터 시작, 이후 시간은 Done부터 진행
    public void StartBurst()
    {
        // 날아갈 동전이 나올 시점을 없애고 터지기 직전으로 이동
        Start(Vector2.zero, 0f);
        for (int i = 0; i < FlyCount; i++)
        {
            _flying[i].StartTime = float.PositiveInfinity;
        }

        _hasBurst = true;
        _isBurstOnly = true;
        _time = Done;
        Burst();
        Draw();
    }

    // time: 멈춘 시간까지 더한 시간, 정해진 간격으로만 계산하고 그림이 바뀐 경우에만 텍스처 갱신
    public void AdvanceTo(float time)
    {
        var isChanged = false;
        while (_time + _heldSeconds + Step <= time)
        {
            Move(Step);
            isChanged = true;
        }

        if (isChanged)
        {
            Draw();
        }
    }

    public void Release()
    {
        // 직접 만든 텍스처 제거
        UnityEngine.Object.Destroy(BackTexture);
        UnityEngine.Object.Destroy(FrontTexture);
    }

    private static Texture2D NewTexture()
    {
        // 도트 경계가 살아 있는 필터 사용
        return new Texture2D(Width, Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
    }

    private static float Pulse(float time)
    {
        // 마지막으로 지난 동전부터 흐른 시간으로 세기 계산
        if (time < 0f)
        {
            return 0f;
        }

        var last = Mathf.Min(Mathf.FloorToInt(time / FlyGap), FlyCount - 1) * FlyGap;
        return Mathf.Clamp01(1f - (time - last) / 0.09f);
    }

    private static float Range(float min, float max)
    {
        return UnityEngine.Random.Range(min, max);
    }

    private static float CoinRadius()
    {
        // 중간 크기가 두 배로 자주 나오게 선택
        var roll = UnityEngine.Random.Range(0, 4);
        return roll == 0 ? 4f : roll == 3 ? 6f : 5f;
    }

    private void Move(float seconds)
    {
        // 보너스가 있으면 터지기 직전에 시간을 멈추고 이미 나온 동전만 움직이기
        var isHolding = _heldSeconds < _holdSeconds && _time + seconds >= Done;
        if (isHolding)
        {
            _heldSeconds += seconds;
        }
        else
        {
            _time += seconds;
        }

        // 금액이 오를수록 더 많은 동전 쏟기, 원금에서 멈춘 동안은 쉬기
        var isPaused = isHolding && _heldSeconds < BonusPause;
        if (!isPaused && _time > CountStart && _time < Done + 0.12f)
        {
            _dueCoins += (68f + 148f * Mathf.InverseLerp(CountStart, Done, _time)) * seconds;
            for (; _dueCoins >= 1f; _dueCoins--)
            {
                var x = Range(4f - HalfWidth, HalfWidth - 4f);
                AddCoin(x, x * Range(0.5f, 1.6f) + Range(-26f, 26f), Range(-75f, 40f));
                if (UnityEngine.Random.value < 0.3f)
                {
                    AddStar(new Vector2(x, HalfHeight + Range(0f, 6f)), new Vector2(Range(-20f, 20f), Range(10f, 50f)), Range(0.2f, 0.4f), White, Range(0.8f, 1.6f));
                }
            }
        }

        // 금액이 확정되는 순간 한 번만 터뜨리기
        if (!_hasBurst && _time >= Done)
        {
            _hasBurst = true;
            Burst();
        }

        // 누적 판매에 막 닿은 동전마다 별빛 내기
        foreach (var coin in _flying)
        {
            var end = coin.StartTime + FlySeconds;
            for (int i = 0; i < 4 && _time >= end && _time - seconds < end; i++)
            {
                AddStar(coin.To, Direction(Range(0f, Tau)) * Range(50f, 130f), Range(0.2f, 0.4f), Gold[UnityEngine.Random.Range(4, 8)], Range(1f, 2.2f));
            }
        }

        MoveCoins(seconds);
        MovePapers(seconds);
        MoveStars(seconds);
    }

    private void Burst()
    {
        // 창 아래로 동전 한꺼번에 쏟기
        for (int i = 0; i < 26; i++)
        {
            var x = Range(-HalfWidth, HalfWidth);
            AddCoin(x, x * Range(1.2f, 2.7f), Range(-150f, -20f));
        }

        // 창 위로 금종이와 별빛 터뜨리기
        for (int i = 0; i < 130; i++)
        {
            var colors = PaperColors[UnityEngine.Random.Range(0, PaperColors.Length)];
            _papers.Add(new Paper
            {
                Position = new Vector2(Range(-48f, 48f), 4f - HalfHeight),
                Velocity = Direction(-Mathf.PI / 2f + Range(-1.02f, 1.02f)) * Range(110f, 470f),
                Front = colors[0],
                Back = colors[1],
                Size = new Vector2(Range(3.6f, 5.6f), Range(4.6f, 7.4f)),
                Angle = Range(0f, Tau),
                Spin = Range(-14f, 14f),
                Flip = Range(0f, Tau),
                FlipSpeed = Range(6f, 14f),
                Phase = Range(0f, Tau),
                Sway = Range(6f, 15f),
                SwaySpeed = Range(2.2f, 3.8f),
                Fall = Range(52f, 98f),
                Vanish = UnityEngine.Random.value
            });
        }

        for (int i = 0; i < 22; i++)
        {
            AddStar(new Vector2(Range(-38f, 38f), -HalfHeight), Direction(-Mathf.PI / 2f + Range(-1.3f, 1.3f)) * Range(140f, 330f),
                Range(0.35f, 0.8f), Gold[UnityEngine.Random.Range(5, 8)], Range(1.2f, 2.6f));
        }
    }

    private static Vector2 Direction(float angle)
    {
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    private void AddCoin(float x, float speedX, float speedY)
    {
        // 창 아래쪽 안에서 나오게 배치
        _coins.Add(new Coin
        {
            Position = new Vector2(x, HalfHeight - 5f),
            Velocity = new Vector2(speedX, speedY),
            Radius = CoinRadius(),
            Phase = Range(0f, Tau),
            Spin = Range(8f, 17f) * (UnityEngine.Random.value < 0.5f ? -1f : 1f)
        });
    }

    private void AddStar(Vector2 position, Vector2 velocity, float life, Color32 color, float size)
    {
        _stars.Add(new Star { Position = position, Velocity = velocity, Life = life, Rest = life, Color = color, Size = size });
    }

    private void MoveCoins(float seconds)
    {
        // 중력으로 떨어뜨리고 화면 아래로 나간 동전 제거
        foreach (var coin in _coins)
        {
            coin.Velocity += new Vector2(-coin.Velocity.x * 0.5f, 430f) * seconds;
            coin.Position += coin.Velocity * seconds;
            coin.Phase += coin.Spin * seconds;
        }

        _coins.RemoveAll(coin => coin.Position.y > Height / 2f + 10f);
    }

    private void MovePapers(float seconds)
    {
        foreach (var paper in _papers)
        {
            paper.Flip += paper.FlipSpeed * seconds;
            if (!paper.IsFalling)
            {
                // 터진 힘이 빠질 때까지 빠르게 감속
                paper.Velocity += (paper.Velocity * -3.3f + new Vector2(0f, 150f)) * seconds;
                paper.Position += paper.Velocity * seconds;
                paper.Angle += paper.Spin * seconds;
                if (paper.Velocity.magnitude < 48f)
                {
                    paper.IsFalling = true;
                    paper.CenterX = paper.Position.x - Mathf.Sin(paper.Phase) * paper.Sway;
                }

                continue;
            }

            // 좌우로 흔들리며 나풀나풀 떨어지기
            paper.Phase += paper.SwaySpeed * seconds;
            paper.CenterX += paper.Velocity.x * seconds;
            paper.Velocity.x -= paper.Velocity.x * 1.6f * seconds;
            paper.Position.x = paper.CenterX + Mathf.Sin(paper.Phase) * paper.Sway;
            paper.Position.y += paper.Fall * (0.4f + 0.9f * Mathf.Abs(Mathf.Cos(paper.Phase))) * seconds;
            paper.Angle = Mathf.Cos(paper.Phase) * 0.9f;
        }
    }

    private void MoveStars(float seconds)
    {
        // 느려지며 사라지는 별빛
        foreach (var star in _stars)
        {
            star.Velocity -= star.Velocity * 3f * seconds;
            star.Position += star.Velocity * seconds;
            star.Rest -= seconds;
        }

        _stars.RemoveAll(star => star.Rest <= 0f);
    }

    private void Draw()
    {
        // 창 뒤: 종이, 쏟아지는 동전, 창 안에 있는 날아갈 동전, 위쪽 섬광
        _dots = _back;
        Array.Clear(_dots, 0, _dots.Length);
        DrawPapers(1f - Mathf.InverseLerp(Done + 1.6f, Done + 2.8f, _time));
        DrawCoins();
        DrawFlying(true);
        DrawFlare((_time - Done) / 0.22f);
        BackTexture.SetPixels32(_dots);
        BackTexture.Apply(false);

        // 창 앞: 날아가는 동전, 별빛, 창이 있을 때만 퍼지는 테두리와 모서리 반짝임
        _dots = _front;
        Array.Clear(_dots, 0, _dots.Length);
        if (!_isBurstOnly)
        {
            DrawRing((_time - Done) / 0.42f);
            DrawRing((_time - Done - 0.1f) / 0.42f);
        }

        DrawFlying(false);
        foreach (var star in _stars)
        {
            DrawCross(star.Position, Mathf.RoundToInt(star.Size * star.Rest / star.Life), star.Color, star.Color);
        }

        if (!_isBurstOnly)
        {
            DrawGlint(-HalfWidth, -HalfHeight, 0f);
            DrawGlint(HalfWidth, 3 - HalfHeight, 0.12f);
            DrawGlint(HalfWidth - 8, HalfHeight, 0.26f);
            DrawGlint(7 - HalfWidth, HalfHeight - 2, 0.38f);
        }

        FrontTexture.SetPixels32(_dots);
        FrontTexture.Apply(false);
    }

    private void Dot(int x, int y, Color32 color, float alpha = 1f)
    {
        // 창 중심 좌표를 아래 줄부터 저장하는 텍스처 자리로 변환
        x += Width / 2;
        y = Height / 2 - 1 - y;
        if (x < 0 || x >= Width || y < 0 || y >= Height || alpha <= 0f)
        {
            return;
        }

        // 반투명은 이미 있는 도트와 섞기
        var index = y * Width + x;
        if (alpha < 1f)
        {
            var under = _dots[index];
            var opacity = (byte)Mathf.Max(under.a, alpha * 255f);
            color = under.a == 0 ? color : Color32.Lerp(under, color, alpha);
            color.a = opacity;
        }

        _dots[index] = color;
    }

    private void DrawCoins()
    {
        foreach (var coin in _coins)
        {
            // 빠른 동전 뒤의 짧은 꼬리
            var speed = coin.Velocity.magnitude;
            for (int i = 1; i <= 3 && speed > 230f; i++)
            {
                var tail = coin.Position - coin.Velocity / speed * (coin.Radius + i * 2f);
                Dot(Mathf.FloorToInt(tail.x), Mathf.FloorToInt(tail.y), Gold[6], 0.75f - i * 0.18f);
            }

            DrawCoin(coin.Position, coin.Radius, coin.Phase);
        }
    }

    // 두께가 있는 금화를 회전 각도에 맞춰 그리기
    private void DrawCoin(Vector2 center, float radius, float phase)
    {
        // 돌아간 만큼 앞면은 좁아지고 옆면은 두꺼워짐
        var radiusX = Mathf.Max(1f, radius * Mathf.Max(0.14f, Mathf.Abs(Mathf.Cos(phase))));
        var thickness = Mathf.Abs(Mathf.Sin(phase)) * radius * 0.32f;
        var growX = 1f + 1f / radiusX;
        var growY = 1f + 1f / radius;
        for (int y = Mathf.FloorToInt(center.y - radius - 2f); y <= center.y + radius + 2f; y++)
        {
            for (int x = Mathf.FloorToInt(center.x - radiusX - thickness - 2f); x <= center.x + radiusX + thickness + 2f; x++)
            {
                var v = (y + 0.5f - center.y) / radius;
                var u = (x + 0.5f - center.x + thickness / 2f) / radiusX;
                var side = (x + 0.5f - center.x - thickness / 2f) / radiusX;
                var face = Length(u, v);
                if (face <= 1f)
                {
                    Dot(x, y, CoinFaceColor(u, v, (1f - face) * Mathf.Min(radiusX * 1.4f, radius), radiusX));
                }
                else if (Length(side, v) <= 1f)
                {
                    // 톱니 무늬 옆면
                    Dot(x, y, Gold[(y & 1) == 0 ? 3 : 2]);
                }
                else if (Length(u / growX, v / growY) <= 1f || Length(side / growX, v / growY) <= 1f)
                {
                    // 바깥 테두리
                    Dot(x, y, Gold[0]);
                }
            }
        }
    }

    private static float Length(float x, float y)
    {
        return Mathf.Sqrt(x * x + y * y);
    }

    private static Color32 CoinFaceColor(float u, float v, float edge, float radiusX)
    {
        // 옆으로 선 동전은 위에서 아래로만 명암
        if (radiusX < 1.8f)
        {
            return v < -0.3f ? White : v < 0.4f ? Gold[5] : Gold[3];
        }

        // 가장자리 띠
        if (edge < 1.05f)
        {
            return u + v < -0.1f ? Gold[6] : Gold[3];
        }

        // 가운데 돋을새김 마름모
        var diamond = Mathf.Abs(u) + Mathf.Abs(v);
        if (diamond < 0.5f)
        {
            return u + v < -0.05f ? Gold[2] : Gold[3];
        }

        if (diamond < 0.68f && u + v > 0f)
        {
            return White;
        }

        // 왼쪽 위에서 비추는 빛
        var light = u * 0.6f + v * 0.8f;
        return light < -0.28f ? Gold[6] : light < 0.3f ? Gold[5] : Gold[4];
    }

    // rest: 1이면 모두 그대로, 0이면 모두 사라짐
    private void DrawPapers(float rest)
    {
        foreach (var paper in _papers)
        {
            // 장마다 다른 때에 줄어들며 사라지기
            var scale = Mathf.Clamp01((rest * 1.35f - paper.Vanish) / 0.35f);
            if (scale <= 0.05f)
            {
                continue;
            }

            // 뒤집힌 만큼 좁아지는 회전 사각형
            var flip = Mathf.Cos(paper.Flip);
            var color = flip >= 0f ? paper.Front : paper.Back;
            var shadow = Color32.Lerp(new Color32(0x5a, 0x2a, 0x08, 255), color, 0.25f);
            var halfWidth = Mathf.Max(0.9f, Mathf.Abs(flip) * paper.Size.x) * scale / 2f + 0.25f;
            var halfHeight = paper.Size.y * scale / 2f;
            var cos = Mathf.Cos(paper.Angle);
            var sin = Mathf.Sin(paper.Angle);
            bool IsInside(float x, float y)
            {
                return Mathf.Abs(x * cos + y * sin) <= halfWidth && Mathf.Abs(y * cos - x * sin) <= halfHeight;
            }

            for (int y = Mathf.FloorToInt(paper.Position.y - 6f); y <= paper.Position.y + 7f; y++)
            {
                for (int x = Mathf.FloorToInt(paper.Position.x - 6f); x <= paper.Position.x + 6f; x++)
                {
                    var dx = x + 0.5f - paper.Position.x;
                    var dy = y + 0.5f - paper.Position.y;
                    if (IsInside(dx, dy))
                    {
                        // 정면을 향한 순간 위쪽 끝만 반짝이기
                        var isHot = Mathf.Abs(flip) > 0.93f && dy * cos - dx * sin < 1.4f - halfHeight;
                        Dot(x, y, isHot ? White : color);
                    }
                    else if (IsInside(dx, dy - 1f) || IsInside(dx - 1f, dy))
                    {
                        // 밝은 책상 위에서도 보이게 아래쪽 갈색 테두리
                        Dot(x, y, shadow);
                    }
                }
            }
        }
    }

    // 창 안에 있는 동안은 창 뒤에 그려 금액을 가리지 않기
    private void DrawFlying(bool isBehind)
    {
        foreach (var coin in _flying)
        {
            var progress = (_time - coin.StartTime) / FlySeconds;
            if (progress <= 0f || progress >= 1f)
            {
                continue;
            }

            // 지나온 길을 따라 흰색에서 노란색으로 옅어지는 꼬리
            for (int i = 26; i > 0; i--)
            {
                var past = progress - i * 0.0075f;
                if (past > 0f && IsInBox(coin.At(past)) == isBehind)
                {
                    DrawCircle(coin.At(past), 3.2f - i * 0.1f, Gold[i < 9 ? 7 : i < 17 ? 6 : 5]);
                }
            }

            if (IsInBox(coin.At(progress)) == isBehind)
            {
                DrawCoin(coin.At(progress), coin.Radius, coin.Phase + _time * coin.Spin);
            }
        }
    }

    private static bool IsInBox(Vector2 position)
    {
        return Mathf.Abs(position.x) < HalfWidth + 2 && Mathf.Abs(position.y) < HalfHeight + 2;
    }

    private void DrawCircle(Vector2 center, float radius, Color32 color)
    {
        for (int y = Mathf.FloorToInt(center.y - radius); y <= center.y + radius; y++)
        {
            for (int x = Mathf.FloorToInt(center.x - radius); x <= center.x + radius; x++)
            {
                if (Length(x + 0.5f - center.x, y + 0.5f - center.y) <= radius)
                {
                    Dot(x, y, color);
                }
            }
        }
    }

    // 창에서 퍼져 나가는 네모 테두리
    private void DrawRing(float progress)
    {
        if (progress <= 0f || progress >= 1f)
        {
            return;
        }

        // 빠르게 커지다가 느려지며 얇아지기
        var spread = 1f - Mathf.Pow(1f - progress, 3f);
        var halfX = Mathf.RoundToInt(HalfWidth + 44f * spread);
        var halfY = Mathf.RoundToInt(HalfHeight + 30f * spread);
        var alpha = 1.25f - progress * 1.1f;
        for (int i = 0; i < Mathf.Max(1, Mathf.RoundToInt(5f * (1f - progress))); i++)
        {
            var color = progress < 0.25f ? White : i > 0 ? Gold[4] : Gold[6];
            for (int x = i + 2 - halfX; x <= halfX - i - 2; x++)
            {
                Dot(x, i - halfY, color, alpha);
                Dot(x, halfY - i, color, alpha);
            }

            for (int y = i + 2 - halfY; y <= halfY - i - 2; y++)
            {
                Dot(i - halfX, y, color, alpha);
                Dot(halfX - i, y, color, alpha);
            }
        }
    }

    // 확정 순간 창 위쪽에서 뻗는 여덟 갈래 빛
    private void DrawFlare(float progress)
    {
        if (progress <= 0f || progress >= 1f)
        {
            return;
        }

        for (int i = 0; i < 8; i++)
        {
            var direction = Direction(i * Mathf.PI / 4f);
            var length = 110f * (1f - progress) * (i % 4 == 0 ? 1f : i % 2 == 0 ? 0.6f : 0.3f);
            for (float distance = 0f; distance <= length; distance += 0.5f)
            {
                var ratio = distance / length;
                Dot(Mathf.FloorToInt(direction.x * distance), Mathf.FloorToInt(direction.y * distance) - HalfHeight,
                    ratio < 0.35f ? White : ratio < 0.7f ? Gold[6] : Gold[5],
                    ratio < 0.6f ? 1f : (1f - progress) * 1.5f * (1f - ratio) + 0.2f);
            }
        }
    }

    // 확정 뒤 창 모서리에서 차례로 커졌다 작아지는 반짝임
    private void DrawGlint(int x, int y, float delay)
    {
        var progress = (_time - Done - 0.15f - delay) / 0.3f;
        if (progress > 0f && progress < 1f)
        {
            DrawCross(new Vector2(x, y), Mathf.RoundToInt(9f * Mathf.Sin(progress * Mathf.PI)), White, Gold[6]);
        }
    }

    private void DrawCross(Vector2 center, int arm, Color32 color, Color32 tip)
    {
        // 가운데는 흰색, 팔 끝은 다른 색
        var x = Mathf.FloorToInt(center.x);
        var y = Mathf.FloorToInt(center.y);
        for (int i = 1; i <= arm; i++)
        {
            var armColor = i > arm * 0.6f ? tip : color;
            Dot(x + i, y, armColor);
            Dot(x - i, y, armColor);
            Dot(x, y + i, armColor);
            Dot(x, y - i, armColor);
        }

        // 큰 반짝임은 대각선도 채우기
        for (int i = 1; i <= arm / 3 && i <= 2; i++)
        {
            Dot(x + i, y + i, color);
            Dot(x - i, y + i, color);
            Dot(x + i, y - i, color);
            Dot(x - i, y - i, color);
        }

        Dot(x, y, White);
    }

    // 쏟아지는 동전
    private sealed class Coin
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Radius;
        public float Phase;
        public float Spin;
    }

    // 터져 나와 나풀거리는 금종이
    private sealed class Paper
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public Color32 Front;
        public Color32 Back;
        public Vector2 Size;
        public float Angle;
        public float Spin;
        public float Flip;
        public float FlipSpeed;
        public float Phase;
        public float Sway;
        public float SwaySpeed;
        public float Fall;
        public float CenterX;
        public float Vanish;
        public bool IsFalling;
    }

    // 짧게 반짝이고 사라지는 별빛
    private sealed class Star
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Life;
        public float Rest;
        public Color32 Color;
        public float Size;
    }

    // 창에서 누적 판매로 휘어 날아가는 동전
    private struct FlyingCoin
    {
        public float StartTime;
        public Vector2 From;
        public Vector2 Bend;
        public Vector2 To;
        public float Radius;
        public float Phase;
        public float Spin;

        public Vector2 At(float progress)
        {
            // 천천히 나와 점점 빨라지는 곡선 위치
            var eased = Mathf.Pow(progress, 1.5f);
            return Vector2.Lerp(Vector2.Lerp(From, Bend, eased), Vector2.Lerp(Bend, To, eased), eased);
        }
    }
}
