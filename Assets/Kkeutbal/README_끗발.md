# 끗발 — 화투 로그라이크 (게임 알고리즘 기말 모작)

원작: Balatro · Unity 6000.3.23f1 · 2D · Windows

## 실행 방법
1. Unity에서 이 프로젝트를 엽니다. (처음 열 때 그림·글꼴을 불러오느라 1~2분 걸릴 수 있어요)
2. 위쪽 메뉴 **끗발 → 1. 게임 씬 만들기** 를 누릅니다.
3. ▶ Play 를 누르면 타이틀 화면이 나옵니다.
   - 사실 아무 씬에서 Play를 눌러도 게임이 자동으로 시작됩니다. (KkeutbalBootstrap)
4. 빌드: 메뉴 **끗발 → 2. 윈도우 빌드** → 프로젝트 폴더의 `Builds/Kkeutbal/Kkeutbal.exe`

## 폴더
| 폴더 | 내용 |
| --- | --- |
| Scripts/Cards | 화투 카드, 48장 정의서(Dictionary), 덱(Stack) |
| Scripts/Jokbo | 족보 판정, 점수 계산, 훈수(백트래킹) |
| Scripts/Charms | 부적 12종, 기운 시너지 |
| Scripts/Shop | 도깨비 장터, 추천(우선순위 선형 탐색) |
| Scripts/Boss | 도깨비 보스 규칙, 봉인 대상 선택 |
| Scripts/Core | 게임 진행, 점수 연출 대기열(Queue), 그림·소리 불러오기 |
| Scripts/UI | 카드·부적 화면, 버튼, 떠오르는 글자 |
| Editor | 씬 자동 생성, 빌드 메뉴, 그림 불러오기 설정 |
| Resources | 그림(카드 48장·부적·도깨비·배경), 글꼴(Noto Sans/Serif KR, OFL), 효과음·배경음 |

## 강의 알고리즘 ↔ 코드
| 강의 | 개념 | 코드 |
| --- | --- | --- |
| 2강 | Stack | `HwatuDeck` 뽑을 더미·버린 더미 |
| 2강 | Queue | `KkeutbalGame.dealQueue` 카드 나눠주기, `ScoreSequencer` 점수 연출 |
| 3강 | Dictionary·Hash | `CardDatabase`, `CharmDatabase`, `ArtLibrary` 캐시, 선택 카드 `HashSet`, 장터 중복 방지 |
| 7강·9강 | 백트래킹 | `HunsuAdvisor` (218가지 조합 탐색) |
| 9강 | 족보 판정 | `JokboEvaluator` |
| 10강 | 시너지 집계 | `CharmSynergyCalculator` |
| 11강 | 우선순위 선형 탐색 | `ShopRecommender`, `BossRule.SelectSealTarget` |

## 아트·사운드
모든 그림은 Python(PIL)으로, 모든 소리는 Python(numpy)으로 직접 그리고 합성했습니다.
글꼴은 Google Noto Sans/Serif CJK KR(SIL Open Font License)을 필요한 글자만 잘라 넣었습니다.
