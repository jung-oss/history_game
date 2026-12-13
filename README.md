# 한국사 첩보 게임 (history_game)

코만도스·쇼군의 그림자식 잠입 전술과 스타크래프트식 캠페인·영웅 구조를 합친 한국사 첩보 게임.
개항(1876)부터 광복(1945)까지를 다루며, 가족과 친구가 한 화면에서 함께(로컬 협동) 플레이한다.

현재 단계: **MVP** — 미션 하나 "남은 문서를 옮겨라 (1920년 1월, 안동 이륭양행 → 압록강 → 신의주)".

## 폴더 안내

| 경로 | 내용 |
| --- | --- |
| `docs/기획/` | 기획 요약, 결정 기록 (기획의 기준 문서) |
| `docs/워크플로우.md` | 두 PC + GitHub + Unity + Claude 작업 흐름 |
| `docs/프로젝트_구조.md` | 저장소·Unity 폴더 구조와 코드 구조 |
| `Assets/`, `Packages/`, `ProjectSettings/` | Unity 프로젝트 (저장소 루트 = Unity 프로젝트 루트) |
| `CLAUDE.md` | Claude가 이 저장소에서 작업할 때 지킬 규칙 |

## 기준 문서

- MVP 설계 문서 (claude.ai 문서): https://claude.ai/artifact/LAMxHzPc2nuPdiqR7xZEkW
- 결정 기록: `docs/기획/결정_기록.md`

## 작업 환경

- Unity 6000.5.9f1 (두 PC 모두 같은 버전), Windows PC
- GitHub 저장소: `jung-oss/history_game` (두 PC 사이 동기화는 GitHub로만)
- Git LFS: 3D 모델·이미지·소리 파일
