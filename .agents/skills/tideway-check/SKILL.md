---
name: tideway-check
description: Tideway Dice의 주사위 규칙, 경제, 세이브 또는 UI 변경 후 회귀 검증과 근거 정리가 필요할 때 사용한다.
---

# 검증 절차

1. 최상위 AGENTS.md와 Docs/STATE.md를 읽는다. 목표 행동 하나와 실패 사례 하나를 결정한다. 규칙 조정이면 기존 JSON을 별도 경로에 남기고 revision을 검토한다.
2. `dotnet run --project Tools/Lab -c Release -- Assets/Resources/Rules/voyage.json 20000 LocalOnly/lab`으로 216개 경우, 재생, 정책 비교를 확인한다. 공개 눈별 36개 합계와 Save / Restore 등가성을 통과시키고 전후 결과를 같은 시드끼리 비교한다.
3. 에디터가 열려 있으면 Table 씬에서 `node Tools/probe-unity.mjs`를 실행한다. 전용 MCP는 해당 프로젝트에 고정한 조회 세 가지만 허용한다. 다른 프로젝트를 임의로 조작하지 않는다.
4. 에디터가 닫혀 있는 복사본에서는 `node Tools/verify.mjs --player`로 EditMode 검사, Windows 빌드, 격리된 포인터 입력, 레이아웃, 재개와 내보내기를 확인한다. 기존 사용자 데이터를 검증에 쓰지 않는다.
5. 결과는 재현 명령과 확인한 숫자를 붙인다. 사용자가 한 일과 도구가 수행한 일을 나눈다. 피드백이 테스트 생성본이면 실사용자 응답에서 제외한다.
