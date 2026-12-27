# 확률 실험

저장소 루트에서 `dotnet run --project Tools/Lab -c Release`를 실행한다. .NET 10 SDK만 있으면 된다. 기본 출력은 LocalOnly/lab이다. 추가 인자는 순서대로 규칙 파일, 정책별 표본 수, 출력 폴더다.

기본 횟수는 정책별 10,000회다. 공개된 전후 비교에서는 20,000회로 지정했다. 각 정책은 .NET 10의 Random(287043)에서 동일한 0이 아닌 시드를 뽑는다. 게임 난수는 Core의 Dice가 만든다. 매번 감당할 수 있는 최고 판돈을 쓰고 보조 키, 대형 윈치 순서로 장착한다. 외항 전용을 제외하고 내항으로 간다. NoHelm 외의 정책은 가능한 즉시 조타한다.

별도 표본 비교는 `dotnet run --project Tools/Lab -c Release -- --holdout LocalOnly/holdout`으로 실행한다. Random(710247)에서 초안과 조정 후에 사용한 2만 개 번호를 제외하고 서로 다른 2만 개를 뽑는다. 7개 규칙 조합마다 Navigator, Beacon, Offshore에 같은 순서로 적용한다. navOnly, beaconOnly, both, neither는 동일 시드에서 두 내항 정책의 완주 여부를 교차 집계한 값이다.

| 정책 | 구간 |
| --- | --- |
| FixedLow | 늘 썰물 |
| ReadRed | 빨간 눈이 1~3이면 썰물, 4~6이면 밀물 |
| Navigator | ReadRed에서 조타권이 있고 3 또는 4일 때 등대 |
| Offshore | Navigator 선택으로 항상 외항 |
| Beacon | 늘 등대 |
| NoHelm | Navigator 선택 후 조타를 전혀 사용하지 않음 |

각 행의 passed1, passed2, arrived는 누적 통과 횟수다. steerPct는 정산된 판 중 조타한 비율이다. netMean은 마지막 보유량과 초기 보유량의 평균 차이다. 단일 판의 수익률과 다르다. 이는 자동 정책 비교이며 사용자의 행동을 나타내지 않는다.
