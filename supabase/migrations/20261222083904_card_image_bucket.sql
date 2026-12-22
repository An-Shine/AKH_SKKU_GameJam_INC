-- 카드의 작은 그림을 공개 주소로 읽는 버킷, 쓰기 정책이 없어 게임에서는 올리거나 지울 수 없음
insert into storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
values ('cards', 'cards', true, 102400, array['image/jpeg']);
