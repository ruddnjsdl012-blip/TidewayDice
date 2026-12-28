# Tideway Dice  ·  달빛 항로

> **로컬 브라우저판**　이 브랜치에는 [연습 항해와 웹 빌드 방법](Docs/WEB.md)이 추가돼 있습니다. `Builds/TidewayDice-Web.html` 파일을 Chrome이나 Edge로 열면 됩니다. 아래의 공개 실행본과 포트폴리오는 Windows v1.0.0 기준입니다.

**빨간 주사위 하나를 먼저 보고, 세 주사위의 합이 어디에 들어갈지 고르세요.** 한 칸 차이로 빗나갔다면 조타권을 지금 쓸지, 다음 판에 남겨 둘지 결정할 수 있습니다.

[**Windows x64 다운로드**](https://github.com/ruddnjsdl012-blip/TidewayDice/releases/download/v1.0.0/TidewayDice-v1.0.0-Windows-x64.zip)　·　[**48초 플레이 영상**](https://raw.githubusercontent.com/ruddnjsdl012-blip/TidewayDice/main/Docs/Media/TidewayDice.mp4)　·　[**포트폴리오 PDF**](https://raw.githubusercontent.com/ruddnjsdl012-blip/TidewayDice/main/Docs/TidewayDice-Portfolio.pdf)　·　[**공고 36개 항목과 구현 근거**](Docs/EVIDENCE.md)

[![달빛 항로의 주사위 테이블. 빨간 눈 3에서 등대 구간과 20칩을 고른 상태](Docs/Media/06-table.png)](https://raw.githubusercontent.com/ruddnjsdl012-blip/TidewayDice/main/Docs/Media/TidewayDice.mp4)

한국어 싱글플레이　/　Unity 6000.3.22f1　/　마우스와 키보드　/　오프라인　/　구매·환전이 없는 가상 칩 전용

## 바로 플레이하기

[릴리스](https://github.com/ruddnjsdl012-blip/TidewayDice/releases/tag/v1.0.0)의 Windows ZIP을 **폴더 전체로 압축 해제**하고 `TidewayDice.exe`를 실행하세요. Unity 설치나 계정은 필요 없습니다. Windows용 서명은 포함하지 않았습니다. [파일 크기와 SHA-256 확인](Docs/QA/package.json)

1. **새 항해 → 내항**으로 시작하세요. 60칩을 가지고 여섯 판 안에 첫 항구의 목표인 95칩을 모으면 됩니다.
2. 빨간 눈을 보고 썰물, 등대, 밀물 중 하나와 판돈을 고릅니다. 흰 주사위 두 개를 굴린 뒤 세 눈의 합으로 정산합니다.
3. 예를 들어 등대에 20칩을 걸고 3 + 6 + 3 = 12가 나오면 20칩을 잃습니다. 조타권으로 11을 만들면 40칩을 얻습니다. 조타권은 항구마다 기본 한 개입니다.
4. 항구를 통과하면 다음 항구에서 쓸 장비를 고릅니다. 세 항구를 모두 통과하면 완주합니다. 외항은 목표가 30칩 높고, 적중할 때 3칩을 더 주며 통과하면 기록에 30점을 더합니다.

| 구간 | 세 눈의 합 | 빨간 눈이 3일 때 | 기본 순이익 |
|---|---|---:|---:|
| 썰물 | 3~9 | 15 / 36 | 판돈의 1배 |
| 등대 | 10~11 | 11 / 36 | 판돈의 2배 |
| 밀물 | 12~18 | 10 / 36 | 판돈의 1배 |

숫자키 **1·2·3**으로 구간, **← →**로 판돈을 고릅니다. **Space**는 굴리기와 일반 정산, **R**은 조타, **F1**은 규칙, **Esc**는 메뉴와 닫기입니다. [간편 설명서](Docs/PLAY.txt)

**오늘의 항해**는 한국 시각 자정을 기준으로 주사위 순서가 바뀝니다. 확정된 선택은 기기에 자동 저장됩니다. **항해 일지**에서 최근 12회의 주사위와 손익을 복기하고 CSV로 내보낼 수 있습니다.

| 항로 선택 | 조타 직전 |
|---|---|
| ![내항과 외항의 목표 비교](Docs/Media/05-chart.png) | ![합계 12를 11로 조정하는 선택](Docs/Media/07-steer.png) |
| **장비 선택** | **세 항구 완주** |
| ![보조 키, 안전망, 빛의 렌즈, 대형 윈치](Docs/Media/10-outfit.png) | ![항해 정산과 난이도 의견](Docs/Media/12-arrival.png) |

## 기획에서 달라진 점

처음에는 **등대만 고르는 전략이 빨간 눈을 읽는 전략보다 더 자주 완주**했습니다. 등대 순이익을 3배에서 2배로 줄이고, 항구별 목표와 기회 수, 외항 보상을 함께 조정했습니다. 같은 시드 20,000개를 각 자동 전략에 적용한 결과입니다.

| 자동 전략 | 초안 완주율 | 조정 후 완주율 |
|---|---:|---:|
| 등대만 선택 | 60.510% | 32.765% |
| 빨간 눈과 조타권에 따라 선택 | 58.735% | 52.305% |
| 같은 판단으로 항상 외항 선택 | 63.275% | 45.835% |

조건부 선택이 등대 고정보다 3,908회 더 완주해 **19.54%p** 앞섰습니다. 조정에 쓰지 않은 별도 시드 2만 개에서도 격차가 19.455%p였습니다. 이때 등대 순이익만 초안대로 되돌리면 격차가 0.700%p로 줄어듭니다. 자동 정책의 결과이며 실제 사용자의 체감 난이도와 재미는 아직 측정하지 않았습니다. [실험 설계와 전후 데이터](Docs/Lab/README.md) · [별도 표본 결과](Docs/Lab/comparison.csv)

## 제작과 검증 자료

| 검토할 내용 | 바로 가기 |
|---|---|
| 기획 의도, 확률과 정산 순서 | [기획 명세](Docs/DESIGN.md) · [화면 동선](Docs/WIREFRAME.md) · [규칙 JSON](Assets/Resources/Rules/voyage.json) |
| 게임 로직과 화면 | [상태 전이](Assets/Game/Core/Voyage.cs) · [게임 진입점](Assets/Game/Runtime/GameApp.cs) · [입체 주사위](Assets/Game/Runtime/DiceStage.cs) |
| AI 작업 환경과 시행착오 | [제작 과정](Docs/WORKFLOW.md) · [프로젝트 지침](AGENTS.md) · [검증 스킬](.agents/skills/tideway-check/SKILL.md) · [MCP](Tools/probe-unity.mjs) |
| 원화, 효과음과 음악 | [생성 프롬프트·선별 기준·폰트 고지](Docs/ASSETS.md) · [사운드](Assets/Game/Runtime/SalonAudio.cs) |
| 테스트 결과 | [프로젝트](Docs/QA/verified.json) · [새 복제본](Docs/QA/clean-checkout.json) · [압축 해제 후](Docs/QA/unpacked.json) · [입력 이력](Docs/QA/ui.csv) |
| 피드백과 한계 | [사용자 테스트 설계](Docs/PLAYTEST.md) · [자동 생성 표본 분석](Docs/QA/feedback.json) · [공고 항목별 근거](Docs/EVIDENCE.md) |

Codex가 기획, 구현, 실험과 검증을 수행한 개인 프로젝트입니다. 내장 imagegen과 Sound로 게임용 그림과 사운드를 제작했습니다. 시연 영상은 Windows 플레이어에서 같은 항해를 자동 입력으로 재현한 화면입니다. 사람의 플레이테스트나 동료 리뷰 실적은 포함하지 않았습니다.

## 소스 열기와 재현

Unity Hub에서 저장소 루트를 추가하고 **6000.3.22f1**로 열어 [Assets/Scenes/Table.unity](Assets/Scenes/Table.unity)를 재생합니다. Windows Build Support가 있는 에디터에서 `Tideway → Build Windows`를 실행하면 `Builds/Windows`에 실행본이 만들어집니다.

```powershell
git clone https://github.com/ruddnjsdl012-blip/TidewayDice.git
Set-Location TidewayDice

# .NET 10 SDK로 주사위 조합과 1,024개 항해 복원, 정책 비교
dotnet run --project Tools/Lab -c Release -- Assets/Resources/Rules/voyage.json 20000 LocalOnly/lab
dotnet run --project Tools/Lab -c Release -- --holdout

# Node.js 20 이상으로 기록 분석 테스트
node --test Tools/feedback.test.mjs

# Windows에서 이 프로젝트의 에디터를 닫은 상태로 실행
node Tools/verify.mjs --player
dotnet run --project Tools/Pack -c Release
```

Unity EditMode **21개**, 기록 분석 **4개**, 주사위 조합 **216개**를 확인했습니다. 1600×900과 1280×960에서 각각 포인터 입력 166회, 화면 캡처 16개, 완주 2회와 실패 1회를 재현했습니다. [검증 환경과 영상·PDF 생성법](Docs/WORKFLOW.md)
