# 작업 인계

## v1.0.0 기준선

- Unity 6000.3.22f1, Windows x64, 한국어, 가상 칩 전용. [Table](../Assets/Scenes/Table.unity)에서 시작한다. 최초 프로젝트와 분리한 저장소에서 `feat/voyage`로 작업했다.
- 규칙 버전 2. [설계](DESIGN.md)와 [항해 JSON](../Assets/Resources/Rules/voyage.json)을 함께 본다. 필수 저장 시점은 항로 확정, 굴림 확정, 정산, 장비 선택이다. 연출 중 종료해도 이미 뽑은 눈은 바뀌지 않는다.
- [밸런스](Lab/README.md)는 초안과 조정 후에 각 12만 회, 별도 표본에서 42만 회 자동 비교했다. 조건부 내항이 등대 고정에 앞선다. 규칙을 바꾸면 기존 로그의 재생 호환성과 버전 변경 필요성을 먼저 검토한다.
- [실행 검사](QA/verified.json)와 [새 복제본](QA/clean-checkout.json)이 일치한다. EditMode 21개, 집계기 4개, 두 해상도에서 166번씩 클릭했다. [압축 해제 후](QA/unpacked.json)에도 동일한 세 항해가 재현됐다.
- 에디터의 버튼 누락을 막으려면 사용자 정의 Graphic의 CanvasRenderer 의존성을 유지한다. [수정 경위와 재현 명령](WORKFLOW.md)에 에디터와 빌드를 분리해 검사하는 이유가 있다.
- 공개 자료에는 자동 입력만 포함한다. 외부 플레이어 모집과 인터뷰를 진행하지 않았다. [관찰 설계](PLAYTEST.md)에서 시작해 공개 눈 이해와 조타 발견을 확인한다. 원본 일지와 개인 메모는 로컬에만 둔다.

## 이어서 작업할 때

`git status -sb`와 프로젝트 경로를 확인한다. 작업 대상이 규칙이면 `Tools/Lab`, 화면이면 해당 `GameApp` 부분 클래스와 [와이어프레임](WIREFRAME.md), 저장이면 [일지 테스트](../Assets/Tests/Editor/JournalTests.cs)부터 읽는다. [검증 스킬](../.agents/skills/tideway-check/SKILL.md)에 따라 기존 결과와 대조하고, 기기별 원본 로그 대신 검증 요약을 갱신한다.
