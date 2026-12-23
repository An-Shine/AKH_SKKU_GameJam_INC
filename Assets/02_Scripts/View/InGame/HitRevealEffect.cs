using System;
using UnityEngine;

// 히트 카드로 모이는 빛과 터진 뒤의 충격파, 섬광, 파편을 480×270 도트 두 장(카드 뒤, 카드 앞)에 그리기
public sealed class HitRevealEffect
{
    // 도트 하나는 기준 해상도의 4픽셀
    public const int DotSize = 4;

    // 클릭부터 터질 때까지의 시간과 터진 뒤 끝날 때까지의 시간
    public const float Charge = 0.62f;
    public const float Duration = Charge + 1.7f;

    private const int Width = 480;
    private const int Height = 270;
    private const float Tau = Mathf.PI * 2f;
    private const int FirstGrade = 3;
    private const int PrismGrade = 8;
    private const int PrismSteps = 256;

    // 카드의 도트 단위 반너비와 반높이
    private const int CardHalfWidth = 40;
    private const int CardHalfHeight = 55;

    private const int RayCount = 90;
    private const float RaySeconds = 0.26f;
    private const int ShardCount = 110;
    private const int EmberCount = 90;

    private static readonly Color32 White = new Color32(255, 255, 255, 255);

    // 3등급부터 Glow와 같은 등급 색, 어두운 색부터 밝은 색까지
    private static readonly Color32[][] Ramps =
    {
        new[] { Hex(0x0c4a1c), Hex(0x35d954), Hex(0x86ec92), Hex(0xd8ffd0) },
        new[] { Hex(0x0c2a66), Hex(0x2f8dff), Hex(0x7ebbff), Hex(0xcdeaff) },
        new[] { Hex(0x3a0f66), Hex(0xa640ff), Hex(0xca89ff), Hex(0xefd2ff) },
        new[] { Hex(0x6e2206), Hex(0xff6a12), Hex(0xffa661), Hex(0xffe2b0) },
        new[] { Hex(0x6b4606), Hex(0xffc21a), Hex(0xffde75), Hex(0xfffbd0) },
        new[] { Hex(0x3b2f7a), Hex(0xc07cff), Hex(0xd9c8ff), White }
    };

    // 8등급의 이어지는 프리즘 색
    private static readonly Color32[] PrismColors =
    {
        Hex(0xf59be6), Hex(0xc07cff), Hex(0x8f86ff), Hex(0x7cc4ff), Hex(0xa2f0dc), Hex(0xeef59a)
    };

    // 반투명을 도트로 섞는 4×4 문턱값
    private static readonly byte[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    private readonly Color32[] _back = new Color32[Width * Height];
    private readonly Color32[] _front = new Color32[Width * Height];

    // 도트마다 미리 구한 카드 가장자리와의 거리, 중심과의 거리, 한 바퀴를 PrismSteps로 나눈 각도
    private readonly short[] _edges = new short[Width * Height];
    private readonly short[] _radii = new short[Width * Height];
    private readonly byte[] _turns = new byte[Width * Height];

    // 거리마다 한 번만 구하는 이번 프레임의 빛 세기
    private readonly float[] _halo = new float[Width + Height];
    private readonly float[] _ring = new float[Width + Height];

    private readonly Color32[] _hues = new Color32[PrismSteps];
    private readonly Color32[] _softHues = new Color32[PrismSteps];
    private readonly Ray[] _rays = new Ray[RayCount];
    private readonly Shard[] _shards = new Shard[ShardCount];
    private readonly Ember[] _embers = new Ember[EmberCount];
    private readonly Vector2 _center;

    // 지금 그리는 도트 판과 등급 색
    private Color32[] _dots;
    private Color32[] _ramp;

    // center: 화면 중심에서 카드 중심까지의 도트 거리 (아래가 +y)
    public HitRevealEffect(Vector2 center)
    {
        // 확대해도 흐려지지 않는 도트 텍스처와 거리 표 준비
        _center = center + new Vector2(Width / 2f, Height / 2f);
        BackTexture = NewTexture();
        FrontTexture = NewTexture();
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                var offset = new Vector2(x + 0.5f - _center.x, y + 0.5f - _center.y);
                var outside = new Vector2(Mathf.Max(Mathf.Abs(offset.x) - CardHalfWidth, 0f), Mathf.Max(Mathf.Abs(offset.y) - CardHalfHeight, 0f));
                var index = IndexOf(x, y);
                _edges[index] = (short)outside.magnitude;
                _radii[index] = (short)offset.magnitude;
                _turns[index] = (byte)Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(offset.y, offset.x) / Tau, 1f) * PrismSteps);
            }
        }
    }

    public Texture2D BackTexture { get; }

    public Texture2D FrontTexture { get; }

    // 화면을 어둡게 덮을 등급의 어두운 색
    public static Color DimColor(int grade)
    {
        return Color.Lerp(Color.black, RampOf(grade)[0], 0.15f);
    }

    public void Start(int grade)
    {
        // 등급 색 표 준비, 8등급만 각도마다 다른 색
        _ramp = RampOf(grade);
        for (int i = 0; i < PrismSteps; i++)
        {
            _hues[i] = grade >= PrismGrade ? PrismAt(i / (float)PrismSteps) : _ramp[1];
            _softHues[i] = Color32.Lerp(_hues[i], _ramp[2], 0.25f);
        }

        // 모여드는 빛줄기, 튀는 파편, 떠다니는 불티의 자리 정하기
        for (int i = 0; i < RayCount; i++)
        {
            _rays[i] = new Ray { Angle = Range(0f, Tau), Distance = Range(110f, 230f), StartTime = Range(0f, Charge - RaySeconds), IsThick = Range(0f, 1f) < 0.5f };
        }

        for (int i = 0; i < ShardCount; i++)
        {
            _shards[i] = new Shard { Angle = Range(0f, Tau), Distance = Range(70f, 250f), Life = Range(0.5f, 1.1f), Length = Range(2f, 6f) };
        }

        for (int i = 0; i < EmberCount; i++)
        {
            _embers[i] = new Ember
            {
                Position = new Vector2(Range(-150f, 150f), Range(-60f, 90f)),
                Rise = Range(14f, 40f),
                Phase = Range(0f, 6f),
                StartTime = Range(0.1f, 0.5f)
            };
        }
    }

    // time: 클릭부터 흐른 시간
    public void Draw(float time)
    {
        // 카드 뒤: 카드를 감싸는 빛과 터지기 전후의 연출
        _dots = _back;
        Array.Clear(_dots, 0, _dots.Length);
        if (time < Charge)
        {
            DrawCharge(time);
        }
        else
        {
            DrawBurst(time - Charge);
        }

        BackTexture.SetPixels32(_dots);
        BackTexture.Apply(false);

        // 카드 앞: 터지는 순간의 흰 화면과 떠다니는 불티
        _dots = _front;
        Array.Clear(_dots, 0, _dots.Length);
        if (time >= Charge)
        {
            DrawEmbers(time - Charge);
            DrawFlash(0.6f * (1f - (time - Charge) / 0.1f));
        }

        FrontTexture.SetPixels32(_dots);
        FrontTexture.Apply(false);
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

    private static Color32 Hex(int rgb)
    {
        return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }

    private static Color32[] RampOf(int grade)
    {
        return Ramps[Mathf.Clamp(grade - FirstGrade, 0, Ramps.Length - 1)];
    }

    private static Color32 PrismAt(float turn)
    {
        // 색 사이를 세 단계로 끊어 도트 느낌 유지
        var position = Mathf.Floor(turn * PrismColors.Length * 3f) / 3f;
        var index = (int)position;
        return Color32.Lerp(PrismColors[index % PrismColors.Length], PrismColors[(index + 1) % PrismColors.Length], position - index);
    }

    private static float Range(float min, float max)
    {
        return UnityEngine.Random.Range(min, max);
    }

    private static float EaseOut(float ratio)
    {
        // 빠르게 시작해 느려지는 움직임
        return 1f - Mathf.Pow(1f - Mathf.Clamp01(ratio), 4f);
    }

    private static int IndexOf(int x, int y)
    {
        // 위에서 센 줄을 아래 줄부터 저장하는 텍스처 자리로 변환
        return (Height - 1 - y) * Width + x;
    }

    private static int TurnOf(float turn)
    {
        return Mathf.FloorToInt(Mathf.Repeat(turn, 1f) * PrismSteps) & (PrismSteps - 1);
    }

    private void DrawCharge(float time)
    {
        // 카드 둘레의 빛이 점점 넓고 밝아지기
        var ratio = time / Charge;
        for (int i = 0; i < _halo.Length; i++)
        {
            _halo[i] = Mathf.Clamp01(1f - i / (10f + 38f * ratio)) * (0.35f + 0.6f * ratio);
        }

        FillByDistance(_edges, _halo, _softHues, TurnOf(-time), 7);

        // 고리 두 개가 카드로 좁혀지기
        for (int i = 0; i < 2; i++)
        {
            var radius = (1f - Mathf.Repeat(ratio * 2f + i * 0.5f, 1f)) * 120f + 38f;
            DrawRing(radius, 1.2f, 0f, 0.7f * ratio, TurnOf(time), 3);
        }

        // 빛줄기가 휘면서 빨려 들어가기
        foreach (var ray in _rays)
        {
            var progress = (time - ray.StartTime) / RaySeconds;
            if (progress <= 0f || progress >= 1f)
            {
                continue;
            }

            var pull = progress * progress;
            var direction = Direction(ray.Angle + 0.5f * (1f - pull));
            var length = ray.IsThick ? 9 : 7;
            for (int i = 0; i < length; i++)
            {
                var distance = Mathf.Lerp(ray.Distance, 44f, pull) + i * (1.5f + 3f * progress);
                var color = i < 2 ? _ramp[3] : i < 6 ? _hues[TurnOf(ray.Angle / Tau)] : Color32.Lerp(_ramp[0], _ramp[1], 0.6f);
                DrawBlock(direction * distance, color, ray.IsThick && i < 3 ? 2 : 1);
            }
        }
    }

    private void DrawBurst(float time)
    {
        // 카드 둘레에 남아 숨쉬다가 사라지는 빛
        var strength = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.25f, 1.68f, time));
        var reach = 46f + 90f * Mathf.Exp(-time * 4f) + 4f * Mathf.Sin(time * 12f);
        for (int i = 0; i < _halo.Length; i++)
        {
            _halo[i] = Mathf.Pow(Mathf.Clamp01(1f - i / reach), 1.3f) * strength;
        }

        FillByDistance(_edges, _halo, _softHues, TurnOf(time * 0.3f), 8);

        // 시간차로 퍼지는 충격파 세 개
        DrawShockwave(time, 330f, 13f, 0f);
        DrawShockwave(time - 0.09f, 250f, 8f, 0.3f);
        DrawShockwave(time - 0.2f, 190f, 4f, 0.6f);
        DrawCross(time);

        // 사방으로 튀며 짧아지는 파편
        foreach (var shard in _shards)
        {
            var progress = time / shard.Life;
            if (progress >= 1f)
            {
                continue;
            }

            var direction = Direction(shard.Angle);
            var distance = 44f + shard.Distance * EaseOut(progress);
            var fall = new Vector2(0f, 18f * progress * progress);
            var size = shard.Length > 3f && progress < 0.6f ? 2 : 1;
            var length = (int)(shard.Length * (1f - progress)) * 2 + 2;
            for (int i = 0; i < length; i++)
            {
                DrawBlock(direction * (distance - i) + fall, i < 2 ? _ramp[3] : _hues[TurnOf(shard.Angle / Tau + 0.1f)], size);
            }
        }
    }

    private void DrawShockwave(float time, float reach, float thickness, float turn)
    {
        // 퍼질수록 얇고 흐려지는 고리, 가운데 줄은 흰색
        var progress = time / 0.75f;
        if (progress > 0f && progress < 1f)
        {
            DrawRing(36f + reach * EaseOut(time / 0.8f), Mathf.Max(1f, thickness * (1f - progress)), 0.35f, 1f - progress * progress, TurnOf(turn), 4);
        }
    }

    // whiteRatio: 고리 두께에서 흰색으로 칠할 가운데 비율
    private void DrawRing(float radius, float halfWidth, float whiteRatio, float alpha, int turn, int steps)
    {
        // 흰 줄은 1을 더한 세기로 구분
        for (int i = 0; i < _ring.Length; i++)
        {
            var gap = Mathf.Abs(i - radius);
            _ring[i] = gap >= halfWidth ? 0f : gap < halfWidth * whiteRatio ? 1f + alpha : alpha;
        }

        for (int i = 0; i < _dots.Length; i++)
        {
            var value = _ring[_radii[i]];
            if (value > 0f)
            {
                var isWhite = value > 1f;
                Blend(i, isWhite ? White : _hues[(_turns[i] + turn) & (PrismSteps - 1)], Quantize(i, isWhite ? value - 1f : value, steps));
            }
        }
    }

    private void DrawCross(float time)
    {
        // 카드 뒤에서 가로세로로 뻗었다가 가늘어지는 섬광
        var strength = Mathf.Exp(-time * 5f);
        if (strength <= 0.05f)
        {
            return;
        }

        var growth = Mathf.Min(1f, time * 12f + 0.3f);
        for (int isVertical = 0; isVertical < 2; isVertical++)
        {
            var length = (isVertical == 1 ? 170f : 235f) * growth;
            for (int along = -(int)length; along <= length; along++)
            {
                var width = 9f * strength * (1f - Mathf.Abs(along) / length);
                for (int across = -(int)width; across <= width; across++)
                {
                    var color = Mathf.Abs(across) < width * 0.5f ? White : _ramp[3];
                    DrawBlock(isVertical == 1 ? new Vector2(across, along) : new Vector2(along, across), color, 1);
                }
            }
        }
    }

    private void DrawEmbers(float time)
    {
        // 위로 떠오르다가 깜빡이며 사라지는 불티
        foreach (var ember in _embers)
        {
            var age = time - ember.StartTime;
            if (age <= 0f || age >= 1.4f || time >= Duration - Charge || (age >= 0.8f && (int)(age * 20f) % 2 == 0))
            {
                continue;
            }

            var position = ember.Position + new Vector2(3f * Mathf.Sin(age * 4f + ember.Phase), -ember.Rise * age);
            var color = (int)ember.Phase % 3 == 0 ? _ramp[3] : _hues[TurnOf(ember.Phase / 6f)];
            DrawBlock(position, color, ember.Phase > 5f ? 3 : ember.Phase > 2f ? 2 : 1);
        }
    }

    private void DrawFlash(float alpha)
    {
        for (int i = 0; alpha > 0f && i < _dots.Length; i++)
        {
            Blend(i, White, Quantize(i, alpha, 6));
        }
    }

    private void FillByDistance(short[] distances, float[] strengths, Color32[] colors, int turn, int steps)
    {
        // 거리마다 정한 세기로 전체 도트 칠하기
        for (int i = 0; i < _dots.Length; i++)
        {
            var alpha = strengths[distances[i]];
            if (alpha > 0f)
            {
                Blend(i, colors[(_turns[i] + turn) & (PrismSteps - 1)], Quantize(i, alpha, steps));
            }
        }
    }

    private static float Quantize(int index, float alpha, int steps)
    {
        // 세기를 단계로 끊고 단계 사이는 도트 무늬로 섞기
        var threshold = Bayer[(index / Width & 3) * 4 + (index % Width & 3)] / 16f;
        return Mathf.Min(1f, (int)(alpha * steps + threshold) / (float)steps);
    }

    private void Blend(int index, Color32 color, float alpha)
    {
        // 이미 있는 도트 위에 겹치기
        if (alpha <= 0f)
        {
            return;
        }

        var under = _dots[index];
        var opacity = under.a / 255f;
        var result = opacity <= 0f || alpha >= 1f ? color : Color32.Lerp(under, color, alpha / (alpha + opacity * (1f - alpha)));
        result.a = (byte)((opacity + (1f - opacity) * alpha) * 255f);
        _dots[index] = result;
    }

    private static Vector2 Direction(float angle)
    {
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    private void DrawBlock(Vector2 offset, Color32 color, int size)
    {
        // 카드 중심에서 떨어진 자리에 정사각형 도트 칠하기, 화면 밖은 제외
        var left = Mathf.RoundToInt(_center.x + offset.x);
        var top = Mathf.RoundToInt(_center.y + offset.y);
        for (int y = Mathf.Max(0, top); y < Mathf.Min(Height, top + size); y++)
        {
            for (int x = Mathf.Max(0, left); x < Mathf.Min(Width, left + size); x++)
            {
                _dots[IndexOf(x, y)] = color;
            }
        }
    }

    // 카드로 모여드는 빛줄기
    private struct Ray
    {
        public float Angle;
        public float Distance;
        public float StartTime;
        public bool IsThick;
    }

    // 터질 때 튀는 파편
    private struct Shard
    {
        public float Angle;
        public float Distance;
        public float Life;
        public float Length;
    }

    // 터진 뒤 떠다니는 불티
    private struct Ember
    {
        public Vector2 Position;
        public float Rise;
        public float Phase;
        public float StartTime;
    }
}
