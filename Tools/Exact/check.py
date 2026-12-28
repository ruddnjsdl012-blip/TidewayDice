# 게임의 자동 정책을 같은 모델로 정확히 계산해, C# 시뮬레이션 완주율과 맞는지 본다
# 실행: uv run --no-project --with numpy python Tools/Exact/check.py Assets/Resources/Rules/voyage.json
from solve import *
R=json.load(open(sys.argv[1],encoding='utf-8'))
def policy(name):
    out=name=='Offshore'
    from functools import lru_cache
    sys.setrecursionlimit(10000)
    def ch(p,g,c):
        o=1 if out else 0;return play(p,g,o,R['ports'][p]['turns'],R['helm']+(1 if g&1 else 0),c)
    @lru_cache(None)
    def play(p,g,o,t,h,c):
        goal=R['ports'][p]['goal']+(R['outerTarget'] if o else 0)
        if c>=goal:
            return 1. if p==2 else ch(p+1,g|(8 if g&1 else 1),c)
        if t==0 or c<5:return 0.
        v=0
        for a in range(1,7):
            b=0 if a<=3 else 2
            if name=='FixedLow':b=0
            if name=='Beacon' or (name in('Navigator','Offshore','NoHelm') and a in(3,4) and h>0):b=1
            k=20 if c>=20 else 10 if c>=10 else 5
            gain=R['profit'][b]*k+(R['outerBonus'] if o else 0)+(R['heavy'] if k==20 and g&8 else 0)
            x,y,z=T[a,b];W=play(p,g,o,t-1,h,c+gain);L=play(p,g,o,t-1,h,c-k)
            N=play(p,g,o,t-1,h-1,c+gain) if h>0 and name!='NoHelm' else L
            v+=(x*W+y*N+z*L)/6
        return v
    return ch(0,0,R['start'])
sim=dict(FixedLow=3.5,ReadRed=35.625,Navigator=52.305,Offshore=45.835,Beacon=32.765,NoHelm=14.875)
for n,s in sim.items():
    e=policy(n)*100;se=(e*(100-e)/20000)**.5;print(f'{n:10s} 정확 {e:6.3f} | 2만 회 시뮬레이션 {s:6.3f} | 차이 {(s-e)/se:+.2f} 표준오차')
# 칩이 넉넉하면 작은 판돈이 최선이 되는 예
g=Game(R)
def show(p,gb,o,t,h,n,c):
    for a in range(1,7):
        L=list(g.opts(p,gb,o,t,h,n,a));best=max(L,key=lambda x:x[2][c]);mx=max(x[2][c] for x in L if x[1]==2)
        print('빨간 눈',a,'최선:',['썰물','등대','밀물'][best[0]],R['stakes'][best[1]],'칩',round(best[2][c]*100,1),'| 20칩 최선',round(mx*100,1))
print('첫 판 60칩');show(0,0,0,6,1,0,60)
print('첫 항구 85칩, 3판 남음, 조타권 1');show(0,0,0,3,1,0,85)
