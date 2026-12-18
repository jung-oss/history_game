# AGENTS.md — Cursor 등 AI 에이전트 작업 규칙

코드·폴더·역사 표현·저작권에 관한 기본 규칙은 `CLAUDE.md`를 그대로 따른다. 이 파일은 거기에 **미술(이미지 생성·3D 모델) 규칙**을 더한다.

## 1. 먼저 읽을 문서
- `CLAUDE.md` — 작업 규칙
- `docs/프로젝트_구조.md` — 폴더 구조
- `docs/기획/캐릭터_시트_묘사.md` — 인물 9명의 외모·복식·대표 색·영어 프롬프트
- `docs/기획/3D_참고그림_프롬프트.md` — 3D 모델(Tripo)용 참고 그림 만드는 법

## 2. 이미지 생성 (가장 중요)
- 생성한 이미지는 **절대 `Assets/`에 저장하지 않는다.** (Windows에서는 기본 저장 폴더 `assets/`가 Unity의 `Assets/`와 같은 폴더다.)
- 모든 참고 그림은 `art_source/characters/<인물>/` 에 저장한다.
- 파일 이름:
  - 디자인 시트: `<인물>_sheet.png`
  - 3D용 참고 그림: `<인물>_front.png`, `<인물>_side.png`, `<인물>_back.png`
  - 소품: `<인물>_props.png`
  - 다시 만든 그림은 덮어쓰지 말고 `_v2`, `_v3`을 붙인다. 예: `Kang_front_v2.png`
- 3D용 참고 그림 규칙: A포즈(팔을 어깨에서 45도 아래로), 정면·측면·뒷면 각각 한 장, 흰 배경, 그림자 없는 평평한 조명, 손에 소품 없음, 글자·라벨 없음.
- 측면·뒷면은 정면 그림을 **참고 이미지로 넣어** 같은 인물·같은 옷으로 맞춘다.
- 모든 인물은 가상 인물이다. 실존 인물 얼굴을 닮게 하지 않는다. 피·상처 표현 없음.

## 3. 인물 폴더 이름 (접두어)
| 인물 | 폴더·접두어 |
|---|---|
| 한유겸 | Han |
| 소월 | Sowol |
| 윤기상 | Gisang |
| 노석주 | Seokju |
| 윤서진 | Seojin |
| 강태오 | Kang |
| 이말순 | Malsun |
| 문혜련 | Hyeryeon |
| 도하 | Doha |

## 4. Unity로 들어가는 파일 위치 (CLAUDE.md의 `Assets/_Project/` 규칙을 따름)
- Tripo에서 받은 모델: `Assets/_Project/Art/Characters/<인물>/Model/<인물>.fbx`
- 텍스처: `Assets/_Project/Art/Characters/<인물>/Textures/`
- 소품 모델: `Assets/_Project/Art/Props/<소품>/`
- 애니메이션: `Assets/_Project/Animations/` (Common, Types/<유형>, Unique/<인물>, Coop, Enemy, Controllers)
- `.meta`는 만들거나 지우지 않는다. 폴더·파일을 만든 뒤 Unity가 만들게 둔다.

## 5. 작업 순서 (MVP)
강태오(Kang) → 윤서진(Seojin) 순서. 강태오로 "참고 그림 → Tripo → 리깅 → Unity"를 한 번 끝까지 해 본 뒤 다음 인물로 넘어간다.
