"""Rebuild the Korean case study from the repository artwork and QA reports.
Run with Python 3.13 and reportlab 4.4.10 from the repository root.
"""
import csv
import json
from pathlib import Path
from reportlab import rl_config
from reportlab.lib.colors import HexColor
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen import canvas

root = Path(__file__).resolve().parents[1]
res = root / 'Assets/Resources'
docs = root / 'Docs'
media = docs / 'Media'
target = docs / 'TidewayDice-Portfolio.pdf'
repo = 'https://github.com/ruddnjsdl012-blip/TidewayDice'
tree = repo + '/blob/main/'
play = 'https://ruddnjsdl012-blip.github.io/TidewayDice/'
movie = 'https://raw.githubusercontent.com/ruddnjsdl012-blip/TidewayDice/main/Docs/Media/TidewayDice.mp4'
for key, name in [('body', 'IBMPlexSansKR-Medium'), ('bold', 'IBMPlexSansKR-Bold'), ('display', 'Limelight-Regular')]:
    pdfmetrics.registerFont(TTFont(key, str(res / 'Fonts' / (name + '.ttf'))))
W, H = 960, 540
ink, night, teal = '#0A2D34', '#061F28', '#115252'
paper, white, mist = '#F5EEDD', '#FFF6DB', '#C3DDCF'
gold, brass, mint, red = '#F7C572', '#9C6C28', '#83E4C7', '#AD442E'
faded, line = '#426567', '#BAC7B9'
qa = json.loads((docs / 'QA/verified.json').read_text('utf-8'))
scores = []
for path in ['v1', 'v2']:
    with open(docs / 'Lab' / path / 'simulation.csv', encoding='utf-8') as f:
        scores.append({r['policy']: r for r in csv.DictReader(f)})
assert all(x['errors'] == 0 and x['layout'] == 0 for x in qa['player'])
assert all(v['samples'] == '20000' for rows in scores for v in rows.values())
with open(docs / 'Lab/comparison.csv', encoding='utf-8') as f:
    holdout = {r['scenario']: r for r in csv.DictReader(f)}
rl_config.useA85 = 0
c = canvas.Canvas(str(target), pagesize=(W,H), pageCompression=1, invariant=1)
c.setAuthor('Tideway Dice')
c.setTitle('Tideway Dice | 달빛 항로 - Unity 게임 제작 사례')
c.setSubject('부분 공개 주사위 전략 게임의 설계, 밸런스 실험, AI 도구와 빌드 검증')

def box(x,y,w,h,color):
    c.setFillColor(HexColor(color))
    c.rect(x,H-y-h,w,h,fill=1,stroke=0)

def text(x,y,s,size=14,col=ink,font='body',align='l',maxw=None):
    s = str(s)
    w = pdfmetrics.stringWidth(s,font,size)
    if maxw is not None and w > maxw:
        print('Fit',s,'from',size,'to',round(size*maxw/w,2))
        assert size*maxw/w >= 10.8
        size *= maxw/w
        w = maxw
    if align == 'r': x -= w
    if align == 'c': x -= w/2
    assert x >= 0 and x + w <= W+1 and 0 < y < H, (s,x,w)
    c.setFont(font,size)
    c.setFillColor(HexColor(col))
    c.drawString(x,H-y,s)
    return w

def img(path,x,y,w,h):
    c.drawImage(str(path),x,H-y-h,w,h,mask='auto')

def link(x,y,caption,url,dark=False):
    color = gold if dark else teal
    w=text(x,y,caption,12.3,color,'bold')
    box(x,y+4,w,1,color)
    c.linkURL(url,(x,H-y-8,x+w,H-y+14),relative=0,thickness=0)

def lineblock(x,y,lines,col=ink,size=14,step=22,font='body',width=310):
    for n,s in enumerate(lines):
        text(x,y+n*step,s,size,col,font,maxw=width)

def page(n,slug,title,dark=False):
    c.showPage()
    bg,fg,accent = (night,white,gold) if dark else (paper,ink,brass)
    box(0,0,W,H,bg)
    text(44,36,'T I D E W A Y    /    D I C E',11.5,accent,'bold')
    text(916,36,slug,11.5,accent,'bold','r')
    box(44,48,872,1,accent)
    text(44,101,title,32,fg,'bold',maxw=870)
    box(44,491,872,.75,teal if dark else line)
    text(916,517,'0'+str(n)+'   /   06',11,accent,'bold','r')

def foot(label,url,dark=False):
    link(44,517,label,url,dark)

# 01
img(res/'Art/Nightliner.png',0,0,W,H)
text(44,56,'U N I T Y   6     /     G A M E   D E S I G N',12,gold,'bold')
box(44,78,304,1,gold)
text(41,158,'TIDEWAY',64,white,'display')
text(41,230,'DICE',77,gold,'display')
text(44,276,'달빛 항로',27,white,'bold')
lineblock(45,313,['첫 눈을 보고 주사위 세 개의 합을 예측한다.', '한정된 조타권으로 세 항구를 지나는 1인용 게임.'],
          white,15.2,23,'body',355)
box(0,466,W,74,night)
link(44,509,'브라우저에서 플레이',play,True)
link(238,509,'48초 플레이 영상',movie,True)
link(394,509,'소스와 검증 기록',repo,True)
text(916,509,'AI 활용 게임 기획과 개발     /     01',12,mist,'bold','r')

# 02
page(2,'01    /    PLAYER CHOICE','주사위 하나를 먼저 공개한 이유')
img(media/'06-table.png',44,137,551,310)
text(44,469,'Windows 실행 화면    /    빨간 눈 3, 등대 선택, 판돈 20칩',11.8,faded,'body')
for j,(head,body) in enumerate([
    ('관찰할 정보가 있어야 한다',['한 개를 공개하고 한 개만 더 굴리면','어떤 구간은 처음부터 나올 수 없다.','두 개를 굴려 세 구간의 가능성을 남겼다.']),
    ('남은 기회와 판돈을 저울질한다',['시작 자금은 60칩이다. 항구마다 여섯 판','안에 목표에 닿아야 한다. 외항에서는','더 높은 목표와 추가 보상이 기다린다.']),
    ('한 칸 차이는 되돌릴 수 있다',['합계가 한 칸 빗나가면 조타권으로 살린다.','계산해 보니 아낄 이유는 거의 없어, 카드에','조타까지 포함한 확률을 함께 표시했다.'])
]):
    y=151+114*j
    text(625,y,'0'+str(j+1),16,brass,'display')
    text(659,y,head,16.7,ink,'bold',maxw=259)
    lineblock(625,y+28,body,faded,13.6,20,'body',292)
foot('규칙 명세와 설계 결정 보기',tree+'Docs/DESIGN.md')

# 03
page(3,'02    /    CONDITIONAL ODDS','등대를 선택했을 때, 36가지 결과',True)
text(44,133,'빨간 눈은 3으로 고정했다. 표 안의 숫자는 세 주사위의 합이다.',14,mist)
size=42
x0,y0=98,191
text(x0+size*3,163,'두 번째 흰 주사위',12.3,gold,'bold','c')
for i in range(6):
    text(x0+i*size+20,183,str(i+1),13,white,'bold','c')
    text(x0-22,y0+i*size+26,str(i+1),13,white,'bold','c')
    for j in range(6):
        s=3+i+j+2
        color = gold if s in [10,11] else mint if s in [9,12] else '#173B42'
        box(x0+i*size,y0+j*size,size-3,size-3,color)
        text(x0+i*size+19.5,y0+j*size+26,str(s),16,ink if s in range(9,13) else mist,'bold','c')
text(65,463,'행은 첫 번째 흰 주사위의 눈',11.7,mist)
for i,(key,num,col) in enumerate([('적중','11가지',gold),('조타 가능','9가지',mint),('실패','16가지',mist)]):
    y=196+68*i
    box(389,y-13,10,10,col)
    text(410,y,key,14.5,col,'bold')
    text(389,y+26,num,19.5,white,'bold')
img(media/'07-steer.png',530,159,386,217.125)
text(530,402,'실제 판정     3 + 6 + 3 = 12',16.3,gold,'bold')
lineblock(530,428,['등대는 10 또는 11이다. 조타권으로 12를 11로 바꾸면','20칩 손실 대신 40칩을 얻는다. 차이는 60칩이다.'],mist,13.9,22,'body',390)
foot('빨간 눈별 확률 전수표',tree+'Docs/Lab/v2/odds.csv',True)
link(233,517,'합계와 조타 판정 코드',tree+'Assets/Game/Core/TableRules.cs',True)

# 04
page(4,'03    /    BALANCE','같은 곳에만 걸어도 더 유리했던 초안')
text(44,136,'6개 정책에 같은 시드 20,000개를 각각 적용했다. 가로 막대는 세 항구를 모두 통과한 비율이다.',14.2,faded)
box(44,164,14,10,'#BCA983')
text(68,174,'초안',12,faded,'bold')
box(124,164,14,10,teal)
text(148,174,'조정 후',12,faded,'bold')
for y,topic,key in [(220,'등대 고정','Beacon'),(302,'조건부 선택','Navigator'),(384,'외항 전용','Offshore')]:
    text(44,y+9,topic,16.5,ink,'bold')
    for k in range(2):
        rate=f"{100 * int(scores[k][key]['arrived']) / int(scores[k][key]['samples']):.3f}"
        w=float(rate)*5.26
        box(158,y-18+k*24,w,16,'#BCA983' if k==0 else teal)
        text(169+w,y-5+k*24,rate+'%',12.4,ink,'bold')
box(581,164,1,250,line)
text(611,186,'발견',14,red,'bold')
lineblock(611,211,['등대 고정의 완주율이 조건부 선택보다','1.775%p 높았다. 외항이 내항보다 쉬웠다.'],ink,13.7,21)
text(611,273,'조정',14,red,'bold')
lineblock(611,298,['등대 순익을 3배에서 2배로 낮췄다.','외항 추가 목표는 15칩에서 30칩으로,','적중 보너스는 5칩에서 3칩으로 바꿨다.'],ink,13.7,21)
text(611,382,'결과',14,red,'bold')
lineblock(611,407,['조건부 선택이 3,908회 더 완주해 19.54%p 앞섰다.','외항 완주율은 낮아지고 평균 보유 칩은 늘었다.'],ink,13.5,21)
text(44,468,f"별도 시드 2만 개에서 격차는 {holdout['v2']['navMinusBeaconPp']}%p였다. 등대 순이익만 초안으로 돌리면 {holdout['oldCenter']['navMinusBeaconPp']}%p로 줄었다. 모두 자동 플레이 결과다.",12,faded)
foot('전후 데이터와 정책 정의',tree+'Docs/Lab/README.md')
link(246,517,'시뮬레이터 코드',tree+'Tools/Lab/Program.cs')
link(422,517,'별도 표본 대조 실험',tree+'Docs/Lab/comparison.csv')

# 05
page(5,'04    /    AI WORKFLOW','AI가 만든 결과를 게임 안에서 검증하기',True)
lineblock(44,140,['기획 지침과 검증 조건을 소스와 함께 관리했다. 제작에 사용한 도구는 게임을 실행할 때 필요하지 않다.'],mist,14.2,22,'body',865)
for j,(number,title,detail) in enumerate([
    ('01','명세를 나눴다',['Codex로 공개 눈, 합계 구간, 저장 시점과','정산 우선순위를 나눠 정의했다. Unity와 .NET','실험이 같은 JSON 파일에서 규칙을 읽는다.']),
    ('02','조회 권한을 좁혔다',['Unity MCP를 이 프로젝트에 고정했다. 에디터 상태,','열린 씬, 콘솔 상태만 조회하게 한 뒤 반환된 도구','목록과 Table 씬을 검사했다.']),
    ('03','소리를 선별했다',['imagegen으로 제작한 삽화와 Sound의 연주곡,','칩과 주사위 효과음을 적용했다. 거의 무음인 두','종소리는 피크 측정 후 제외했다.'])
]):
    y=193+j*102
    text(44,y,number,18,gold,'display')
    text(87,y,title,17.2,white,'bold')
    lineblock(87,y+23,detail,mist,13.2,18,'body',354)
img(media/'05-chart.png',461,175,455,255.94)
text(461,456,'같은 선택 화면에 적용한 내항과 외항 원화',12,mist)
foot('프로젝트 지침',tree+'AGENTS.md',True)
link(202,517,'MCP 조회 코드',tree+'Tools/probe-unity.mjs',True)
link(371,517,'이미지와 사운드 제작 기록',tree+'Docs/ASSETS.md',True)

# 06
page(6,'05    /    VALIDATION','실행본에서 남긴 검증 기록')
for i,(num,lab) in enumerate([
    ('216','주사위 조합 전수 검사'),('1,024','시드 기반 항해 복원'),(f"{len(qa['editMode'])} / {len(qa['editMode'])}",'Unity EditMode 통과'),(str(sum(s['clicks'] for s in qa['player'])),'두 화면비의 자동 클릭 합계')
]):
    x=44+i*222
    text(x,162,num,32,teal,'display')
    text(x,188,lab,13.7,ink,'bold')
    box(x,204,203,1,line)
img(media/'16-detail.png',44,228,406,228.375)
text(477,245,'에디터에서만 사라진 버튼',17.4,red,'bold')
lineblock(477,271,['플레이어와 에디터의 캡처를 대조해 일부 UI의 렌더러 누락을','찾았다. 컴포넌트 의존성을 명시하고 화면별 자동 검사에 추가했다.'],ink,13.5,21,'body',436)
text(477,334,'실패와 재개도 검증했다',17.4,red,'bold')
lineblock(477,360,['두 해상도에서 각각 3회 항해와 16개 화면을 확인했다. 조타 직전','이어하기, 칩 정산, 실패, 상세 기록, CSV 저장까지 입력으로 검증했다.'],ink,13.5,21,'body',436)
text(477,423,'확인 범위',14.8,teal,'bold')
lineblock(477,445,['AI 에이전트가 구현과 자동 검증을 수행한 사례다. 외부 플레이어의','난이도 평가와 재미에 대한 판단은 후속 사용자 테스트 과제다.'],faded,12.7,18,'body',436)
foot('빌드와 테스트 요약',tree+'Docs/QA/verified.json')
link(229,517,'정확한 확률 계산',tree+'Docs/Lab/exact.md')
link(413,517,'GitHub 저장소',repo)
c.save()
print(target)
