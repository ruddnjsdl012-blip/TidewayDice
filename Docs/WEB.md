# 브라우저에서 달빛 항로 플레이하기

공개 주소는 https://ruddnjsdl012-blip.github.io/TidewayDice/ 이다. 아래는 HTML 파일 하나로 받아 오프라인에서 할 때의 설명이다.

## 승부 항해 v1.2

[승부 연습](https://ruddnjsdl012-blip.github.io/TidewayDice/?practice=2)에서는 굴리기를 누르고 마지막 주사위 앞에서 고른다. 1번 등대 유지 후 R로 조타하면 100칩, 2번 밀물 전환은 80칩, 3번 등대 더블은 20칩이 된다. [선택 조건과 손익](SHOWDOWN.md)을 참고한다. 연습은 새로고침하면 같은 시드로 초기화된다. 실제 진행은 **출항 → 승부 항해**에서 시작한다. 기존 [기본 연습](https://ruddnjsdl012-blip.github.io/TidewayDice/?practice=1)과 오늘의 항해도 남아 있다.

## 기본 연습의 첫 판을 바로 해 보기

**Builds/TidewayDice-Web.html**을 Chrome이나 Edge로 연다. 이 파일 안에 Unity 게임, 그림, 한글 폰트와 사운드가 모두 들어 있다. 게임 플레이에는 서버나 네트워크 연결이 필요 없다. 제작 노트와 Windows 다운로드 링크는 기존 GitHub 자료로 연결된다.

1. 상단의 **기본 연습**를 고른다. 빨간 주사위 3이 공개되고 등대와 20칩이 선택된 상태에서 시작한다. 다른 구간과 판돈으로 바꿀 수도 있다.
2. 그대로 **주사위 굴리기**를 누르면 합계 12가 나온다. 조타권으로 11을 만들면 100칩으로 첫 항구를 통과한다. 일반 정산을 택하면 40칩이 남는다.
3. 장비를 하나 고르고 다음 항구로 이동한다. 연습을 처음부터 다시 하려면 페이지를 새로 고친다.
4. **출항**에서 승부 항해와 일반 항해와 오늘의 항해를 시작할 수 있다. 판정 보류 중에도 확정된 눈은 저장된다. 같은 브라우저와 같은 파일 경로에서 다시 열어 이어서 진행한다.

| 기능 | 자유 항해 | 연습 항해 |
|---|---|---|
| 첫 화면 | 출항 화면 | 영상의 첫 판 |
| 새 항해 | 매번 다른 주사위 순서 | 영상과 같은 번호 287054 |
| 일지와 옵션 | 브라우저에 저장 | 현재 페이지에서만 유지 |
| CSV | tideway- 로 시작 | tideway-practice- 로 시작 |

시크릿 모드, 사이트 데이터 삭제, 브라우저별 로컬 파일 정책에 따라 이어하기 기록을 잃을 수 있다. 일지를 보관하려면 **항해 일지 → CSV 내려받기**로 저장한다. 내려받은 파일은 판마다 정산한 기록이며 이어하기 파일로 가져오는 기능은 없다.

## 확인한 동작

[입력과 화면 캡처를 검증하는 코드](../Tools/verify-web.mjs)는 별도 브라우저 프로필을 만들고, 직접 클릭과 단축키를 사용한다. HTML 한 파일로 검사할 때는 브라우저 네트워크를 끈다. 테스트 전용 모드나 개발 콘솔에서 칩, 난수, 현재 단계를 강제로 바꾸지 않는다.

- 시연과 같은 10판에서 조타 3회와 두 장비 선택을 거쳐 235칩으로 완주했다. CSV의 모든 판을 [Windows 자동 표본](QA/simulated-turns.csv)의 같은 항해 번호와 대조했다. 자동 난이도 응답은 브라우저에서 누르지 않아 미응답으로 비교했다.
- 자유 항해에서 정산 전 연습으로 이동한 뒤 돌아와서 같은 단계로 재개했다. 규칙 표시와 닫기, 전체 화면 전환도 확인했다.
- [브라우저 재실행 검사](../Tools/verify-restart.mjs)는 비어 있는 프로필로 시작해 같은 HTML을 세 번 연다. 처음에는 결과를 정산하기 전에 닫는다. 두 번째는 복원한 화면과 첫 화면을 비교하고 정산한다. 세 번째는 정산 뒤의 턴과 잔액이 유지되는지 확인한다.
- 모바일은 844×390과 390×844의 터치 모의 환경을 썼다. 굴림, 조타, 모드 전환과 화면 회전까지 검사했다. 실제 휴대전화 성능이나 사람의 사용성 평가까지 측정한 결과는 없다.
- [브라우저판 테스트 기록](QA/Web/README.md)에는 실행별 JSON, 빌드 크기, 실제 화면이 있다. 브라우저 자동화에서 캡처하는 동안 그래픽 드라이버의 ReadPixels 성능 경고가 있었다. 게임 오류와 화면 상태 실패는 별도로 검사했다.

## 다시 빌드하기

Unity 6000.3.22f1, Web Build Support, Node.js 20 이상이 필요하다. 에디터의 Build Profiles에서 Web 플랫폼으로 전환한 다음 `Tideway → Build Web`을 실행한다. 에디터를 닫고 배치 모드로 실행할 때는 아래 명령을 쓴다. 프로젝트 이름과 파일 경로에 공백이 있을 때도 인자가 분리되지 않도록 전체 경로를 따옴표로 감싼다.

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe'
$project = (Get-Location).Path
$arguments = @('-batchmode','-nographics','-buildTarget','WebGL','-projectPath',('"' + $project + '"'),'-executeMethod','Tideway.Editor.BrowserBuild.Build','-quit','-logFile','web-build.log')
$process = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -WindowStyle Hidden
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw 'Check web-build.log' }
node Tools/web-package.mjs
```

[빌드 코드](../Assets/Editor/BrowserBuild.cs)는 실행 전의 템플릿, 압축, 캐시와 시작 화면 설정을 보존한다. [패키징 코드](../Tools/web-package.mjs)는 같은 WebAssembly 출력에서 HTTP로 열 수 있는 `Builds/Web`과 단일 HTML을 만든다. [Unity 웹 배포 안내](https://docs.unity3d.com/6000.3/Documentation/Manual/webgl-deploying.html)와 [JavaScript 연동 안내](https://docs.unity3d.com/6000.3/Documentation/Manual/web-interacting-browser-js.html)를 참고했다.

```powershell
# 테스트용 라이브러리는 LocalOnly 안에만 설치한다.
npm.cmd install --prefix LocalOnly --ignore-scripts --no-save playwright-core@1.66.1
node Tools/verify-showdown.mjs --viewport=1280x960
node Tools/verify-showdown.mjs --offline --touch
node Tools/verify-web.mjs --offline
node Tools/verify-web.mjs --offline --touch
node Tools/verify-restart.mjs
node Tools/verify-web.mjs

# 로컬 웹 서버로 직접 볼 때만 실행한다. Ctrl+C를 누르면 닫힌다.
node Tools/web-server.mjs
```

`TIDEWAY_BROWSER`에 Chrome 또는 Edge 실행 경로를, `TIDEWAY_HTML`에 검사할 단일 HTML 파일의 경로를 지정할 수 있다. 별도 경로가 없으면 프로젝트의 Builds 폴더를 사용한다. 브라우저 검증은 실행마다 `LocalOnly/web-*` 아래에 기록한다. 로컬 서버는 127.0.0.1에서 빌드 파일만 제공한다.
