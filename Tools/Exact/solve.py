"""Assets/Resources/Rules/voyage.json의 완주 확률을 난수 없이 계산하고 후보 규칙과 비교한다.
실행: uv run --no-project --with numpy python Tools/Exact/solve.py Assets/Resources/Rules/voyage.json
"""
# 후보 규칙별로 최선의 완주 확률과, 실제로 고민이 되는 선택의 비율을 정확히 계산한다
import json,sys,copy
import numpy as np
sys.stdout.reconfigure(encoding='utf-8')
def band(s): return 0 if s<=9 else 1 if s<=11 else 2
T={}
for a in range(1,7):
    for b in range(3):
        h=n=0
        for x in range(1,7):
            for y in range(1,7):
                s=a+x+y
                if band(s)==b:h+=1
                elif band(s-1)==b or band(s+1)==b:n+=1
        T[a,b]=(h/36,n/36,(36-h-n)/36)
M=420;C=np.arange(M);RUD,NET,LAN,WIN=1,2,4,8
class Game:
    def __init__(s,R,carry=False,cap=9,save='opt',stake='opt',steer_bonus=0,keep=0,gear=None,route='opt'):
        s.R=R;s.carry=carry;s.cap=cap;s.save=save;s.stake=stake;s.keep=keep;s.gear=gear;s.route=route;s.m={}
    def chart(s,p,g,h):
        k=('c',p,g,h)
        if k not in s.m:
            a=s.port(p,g,h,0);b=s.port(p,g,h,1)
            s.m[k]=a if s.route=='in' else b if s.route=='out' else np.maximum(a,b)
        return s.m[k]
    def after(s,p,g,h):
        if p==2:return np.ones(M)
        k=('a',p,g,h)
        if k not in s.m:
            hh=h if s.carry else 0
            c=[s.chart(p+1,g|q,hh) for i,q in enumerate((1,2,4,8)) if not g&q and (s.gear is None or i==s.gear[p])]
            v=np.max(c,0)
            if s.keep: v=v[np.minimum(C+s.keep*h,M-1)]
            s.m[k]=v
        return s.m[k]
    def start_h(s,g,h): return min(s.cap,h+s.R['helm']+(1 if g&RUD else 0))
    def port(s,p,g,h,o): return s.val(p,g,o,s.R['ports'][p]['turns'],s.start_h(g,h),1 if g&NET else 0)
    def goal(s,p,o): return s.R['ports'][p]['goal']+(s.R['outerTarget'] if o else 0)
    def opts(s,p,g,o,t,h,n,a):
        R=s.R
        for b in range(3):
            for i,k in enumerate(R['stakes']):
                gain=R['profit'][b]*k+(R['outerBonus'] if o else 0)+(R['beacon'] if b==1 and g&LAN else 0)+(R['heavy'] if i==2 and g&WIN else 0)
                cost=k-(R['refund'] if n else 0)
                up=np.minimum(C+gain,M-1);dn=np.maximum(C-cost,0)
                W=s.val(p,g,o,t-1,h,n)[up];L=s.val(p,g,o,t-1,h,0)[dn]
                St=s.val(p,g,o,t-1,h-1,n)[up] if h>0 else None
                nr=L if h==0 else St if s.save=='always' else np.maximum(St,L)
                x,y,z=T[a,b];q=np.where(C>=k,x*W+y*nr+z*L,-1)
                yield b,i,q,up,dn,St,L
    def val(s,p,g,o,t,h,n):
        k=(p,g,o,t,h,n)
        if k in s.m:return s.m[k]
        v=np.zeros(M)
        if t>0:
            for a in range(1,7):
                L=list(s.opts(p,g,o,t,h,n,a));Q=np.stack([x[2] for x in L])
                if s.stake=='max':
                    top=np.where(C>=20,2,np.where(C>=10,1,0));idx=np.array([x[1] for x in L])
                    Q=np.where(idx[:,None]==top[None],Q,-1)
                v+=np.maximum(Q.max(0),0)/6
        v=np.where(C>=s.goal(p,o),s.after(p,g,h),np.where(C<s.R['stakes'][0],0,v))
        s.m[k]=v;return v
    def best(s): return s.chart(0,0,0)[s.R['start']]
    # 최선으로 플레이할 때 실제로 만나는 상황에서 어떤 선택이 최선인지 센다
    def walk(s):
        from collections import defaultdict
        st=dict(near=0.,savebest=0.,saveclose=0.,bets=0.,notmax=0.,beacon=0.,steered=0.,turns=0.);gears=defaultdict(float);routes=[0,0]
        ports={(0,0,0):{s.R['start']:1.}}
        for p in range(3):
            nxt=defaultdict(lambda:defaultdict(float))
            for (g,h0,_),D in ports.items():
                a=s.port(p,g,h0,0);b=s.port(p,g,h0,1);cur=defaultdict(float)
                for c,w in D.items():
                    o=1 if (s.route=='out' or (s.route!='in' and b[c]>a[c]+1e-12)) else 0;routes[o]+=w
                    cur[o,s.R['ports'][p]['turns'],s.start_h(g,h0),1 if g&NET else 0,c]+=w
                while cur:
                    new=defaultdict(float)
                    for (o,t,h,n,c),w in cur.items():
                        if c>=s.goal(p,o):
                            if p<2:
                                hh=h if s.carry else 0;c2=min(c+s.keep*h,M-1)
                                cand=[(s.chart(p+1,g|q,hh)[c2],q) for i,q in enumerate((1,2,4,8)) if not g&q and (s.gear is None or i==s.gear[p])]
                                q=max(cand)[1];gears[p,q]+=w;nxt[g|q,hh,0][c2]+=w
                            continue
                        if t==0 or c<5:continue
                        for a in range(1,7):
                            key=('o',p,g,o,t,h,n,a)
                            if key not in s.m:s.m[key]=list(s.opts(p,g,o,t,h,n,a))
                            L=s.m[key];b,i,q,up,dn,S,Lo=max(L,key=lambda x:x[2][c]);w6=w/6
                            st['bets']+=w6;st['beacon']+=w6*(b==1);top=2 if c>=20 else 1 if c>=10 else 0;st['notmax']+=w6*(i!=top and q[c]>max(x[2][c] for x in L if x[1]==top)+1e-9)
                            x,y,z=T[a,b]
                            new[o,t-1,h,n,int(up[c])]+=w6*x;new[o,t-1,h,0,int(dn[c])]+=w6*z
                            if h==0:new[o,t-1,h,0,int(dn[c])]+=w6*y
                            else:
                                st['near']+=w6*y;sv=Lo[c]>S[c]+1e-9;st['savebest']+=w6*y*sv;st['saveclose']+=w6*y*(abs(Lo[c]-S[c])<.05)
                                if sv:new[o,t-1,h,0,int(dn[c])]+=w6*y
                                else:new[o,t-1,h-1,n,int(up[c])]+=w6*y;st['steered']+=w6*y
                    cur=new
            ports=nxt
        return st,dict(gears),routes
def rep(name,R,**k):
    g=Game(R,**k);b=g.best();st,ge,ro=g.walk()
    al=Game(R,**{**k,'save':'always'}).best();mx=Game(R,**{**k,'stake':'max'}).best()
    i=g.port(0,0,0,0)[R['start']];o=g.port(0,0,0,1)[R['start']]
    print(f"{name:26s} 최선 {b*100:6.2f} | 무조건 조타 {al*100:6.2f} | 최대 판돈만 {mx*100:6.2f} | 아끼는 게 최선 {st['savebest']/st['near']*100:5.1f}% 박빙 {st['saveclose']/st['near']*100:4.1f}% | 최대판돈 아님 {st['notmax']/st['bets']*100:4.1f}% | 등대 {st['beacon']/st['bets']*100:4.1f}% | 조타/항해 {st['steered']:.2f} 판 {st['bets']:.1f}")
    return g,ge,ro
if __name__=='__main__':
    R=json.load(open(sys.argv[1],encoding='utf-8'))
    g,ge,ro=rep('지금 규칙',R);print('장비',{k:round(v,3) for k,v in ge.items()},'항로',[round(x,3) for x in ro])
    for G in [(0,1),(0,2),(0,3),(1,0),(2,0),(3,0),(2,3),(3,2),(1,3)]:print('장비 순서',G,round(Game(R,gear=G).best()*100,2),end=' ; ')
    print()
    rep('이월',R,carry=True)
    rep('이월 최대3',R,carry=True,cap=3)
    for k in (5,10,15,20):rep(f'남긴 조타권 {k}칩',R,keep=k)
    for k in (5,10):rep(f'이월+{k}칩',R,carry=True,keep=k)
