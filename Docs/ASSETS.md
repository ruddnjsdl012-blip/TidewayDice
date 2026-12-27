# 시청각 리소스와 선택 기준

제작 도구는 Codex 내장 imagegen과 Sound다. 이미지에는 글자나 판정 정보가 없고 글꼴, 구간, 주사위, 칩, 손익은 게임에서 그린다. 주사위는 둥근 메시와 자체 셰이더를 쓰며 장식은 선과 원으로 구성한 벡터 메시다. 배경은 원본 PNG의 비율을 유지하고, 소리는 짧은 입력용 PCM과 배경용 Vorbis로 구분한다. [임포트 설정](../Assets/Editor/ImportArt.cs)이 재적용 경로다.

### 소리 선별

원본은 48kHz 16비트 스테레오다. 주사위와 칩의 피크는 각각 19,334와 15,029였다. 입항 알림용으로 시도한 벨 두 개는 각각 피크 6, 14로 거의 무음이어서 제외했다. 입력음의 재생 간격을 조정해 정산과 입항을 구분한다. 생성 세션 데이터와 임시 다운로드 링크는 배포하지 않는다.

### 글꼴

[IBM Plex Sans KR](https://github.com/IBM/plex)의 Medium과 Bold, [Limelight](https://github.com/google/fonts/tree/main/ofl/limelight)를 사용했다. IBM Plex는 로컬에 있던 원본 글꼴과 동봉 고지문에서, Limelight는 Google Fonts에서 가져왔다. [Plex 고지문](../ThirdParty/IBMPlexSansKR-OFL.txt)과 [Limelight 고지문](../ThirdParty/Limelight-OFL.txt)을 배포본에도 포함한다.

### 적용한 프롬프트

#### [CompassDie.png](../Assets/Brand/CompassDie.png)

앱 아이콘 전용. 본편에서는 메시와 셰이더가 실제 눈을 그린다.

> Use case: logo-mark. Square 1:1 game icon artwork, full bleed no rounded frame. A single, large, rich red enamel rounded six-sided die in three quarter view, tilted with elegant dimensional brass glints, ivory circular pips: five on the top face, one on the broad front side, three on the other. Strong simplified graphic silhouette. Behind it, an eight point golden nautical compass rose extending left and right past the die and two small curling Art Deco sea waves at the bottom. The die is the dominant shape occupying about 65 percent width. Solid very dark petrol teal background to the edges, subtle gradient. Sumptuous 1930s transatlantic ocean liner travel poster, polished graphic vintage screenprint with clean flat shapes. Restrained gold, ivory, midnight teal and vermilion. Centered, readable at tiny taskbar icon size. NO letters, no logo text, no signature, no watermark, no lettering, no compass directions, no numbers, no additional dice.

#### [Nightliner.png](../Assets/Resources/Art/Nightliner.png)

출항 화면 왼쪽에 제목을 얹을 여백과 우측 선박, 밝은 달이 있는 시안.

> Use case: stylized-concept. A single full-bleed, panoramic horizontal 16:9 hand-painted illustration as the title screen background plate of an original 1930s ocean liner strategy dice game. Art direction: very polished art deco transatlantic travel poster in screenprinted gouache, sumptuous midnight teal / prussian blue shadows, limited warm brass gold windows, hints of salmon vermilion, brilliant pale butter full moon; purposeful hand-painted shapes and beautiful fine silkscreen grain, richly designed with graphic silhouettes, absolutely gorgeous. From the dark water level looking slightly up at one magnificent enormous vintage ocean liner at night, bow pointing to the right, in three-quarter view with three elegant raked red-and-black smokestacks, rows of warm golden illuminated windows, streamlined dramatically foreshortened hull and a sweeping gold wake taking one's eye to the lower right. An enormous circle of luminous cream FULL MOON behind the ship and wisps of flowing postercut cloud and dark stars. A few geometric towers with tiny lights on a DISTANT horizon. The entire focal ship, moon and brightest reflections occupy the RIGHT 60 percent ONLY. The ship silhouette fills most of that area, bow on far right, stern at about halfway across frame. Top of moon has breathing room. The LEFT 40 percent must be uncluttered, dark low-contrast teal open night sky, very faint angular clouds and subtly glinting black ocean reserved for separate text I will place there. Keep the sky and ocean continuous, no sharp division or panel. Dramatic exaggerated ocean waves curl into the foreground. Exceptional elegant vintage lithograph composition with fresh clean edges, not photorealistic, not a 3D render. ABSOLUTELY NO TYPOGRAPHY, NO TEXT, no lettering, no names, no logos, no frame, no border, no dice, no UI, no watermark. Wide 16:9.

#### [Compass.png](../Assets/Resources/Art/Compass.png)

시선이 주사위에 모이도록 명암이 낮은 벨벳과 나침반 문양을 선택.

> Use case: stylized-concept. Asset type: a full-bleed, very wide landscape BACKGROUND plate for an original nautical casino dice game, 16:9 aspect. A flat directly overhead orthographic view of a luxurious vintage 1930s ocean liner casino table. Deep dark petrol teal GREEN velvet felt with a subtle mottled tactile grain, subtly brighter cool teal pool of light at upper center and a soft vignette. The felt is a large expanse of rich blank space, filling over NINETY PERCENT of the image to every edge. A faded oversize nautical compass rose with very precise radial fine double brass etched linework, art deco rays, tiny tick marks and a stylized eight-point nautical star, embedded very softly in the fabric, is centered exactly at 50% across and 45% down. The faded brass ink has very very low contrast against felt so other, much bolder game objects can be overlaid. Outer four corners only hint at inlaid streamlined art deco golden trim, ornate sweeping engraved brass wave and fan patterns round the corners and small mahogany edge. Symmetric luxurious craft, stylized illustrated gouache travel poster meets textured casino table surface. Straight overhead view, no perspective distortion. No side lighting cast shadows. NO dice, no cards, no objects, no chips, no betting boxes, no writing, no North South letters, no labels, no numbers, no characters, no logos, no UI, no watermarks. Rich dark teal green velvet felt unbroken and empty across most of the image.

#### [Harbor.png](../Assets/Resources/Art/Harbor.png)

등대와 수평선의 잔잔한 형태를 내항 표식으로 사용.

> Use case: illustration-story. A panoramic, very wide vintage art deco 1930s travel poster illustration for an original maritime game. A peaceful sheltered port at blue hour, flat calm dark turquoise water reflecting warm golden lighthouse windows and scattered stars. Small elegant houses with glowing windows cling to a rocky cliff on the right. A striped lighthouse at the right third throws a diagonal soft beam, a tiny cream passenger steamer approaches from the left with reflections and a long gold wake. Crescent moon low in the sky. Peaceful, navigable, inviting. Inky prussian blue, rich petrol teal, butter cream, little pops of vermilion. Screen printed gouache, precise graphic cut paper shapes and silkscreen grain. Very wide full bleed horizontal aspect ratio ideally 2.8:1 landscape. The middle horizontal strip, from 21 to 79 percent height, is critical: compose the lighthouse lantern room, horizon, ship and crescent moon within this strip so that it can be cropped into a wide ticket. No text, no logos, no letters, no numbers, no border, no type, no watermark, no UI.

#### [Offshore.png](../Assets/Resources/Art/Offshore.png)

비스듬한 선체와 석양의 주황색으로 외항을 구분.

> Use case: illustration-story. A panoramic, very wide vintage art deco 1930s travel poster illustration for an original maritime game. A tiny elegant steamship with three red funnels, riding a huge dramatic curling teal ocean swell far offshore, tilted up, prow toward the right. Big majestic angular peaks of black rock on the left, waves throwing cream foam, dramatic burnt vermilion sunset and a giant golden disc of the sun behind the steamer at sea level. Stormy, dangerous, thrilling, but beautiful. Inky prussian blue, rich petrol teal, warm brass, butter cream, generous red-orange sunset. Screen printed gouache, precise graphic cut paper shapes and silkscreen grain. Very wide full bleed horizontal aspect ratio ideally 2.8:1 landscape. The middle horizontal strip, from 21 to 79 percent height, is critical: compose the ship, sun disc center, wave and horizon within this strip so that it can be cropped into a wide ticket. No text, no logos, no letters, no numbers, no border, no type, no watermark, no UI.

#### [Roll.wav](../Assets/Resources/Audio/Roll.wav)

첫 충격 전 여백과 잔향을 정리하여 0.71초로 편집.

> Original foley for an art deco ocean liner dice game interface. Close clean stereo room sound, two chunky ivory dice tossed on a felt lined wooden tray, beginning immediately with crisp distinct hard clicks, short bouncing tumble slowing to rest smoothly at 0.85 seconds, very short room tail into silence. No voices, music or background.

#### [Chip.wav](../Assets/Resources/Audio/Chip.wav)

판돈, 구간과 정산 반응용. 시작 공백을 줄여 0.275초로 편집.

> One single very crisp and satisfying pair of heavy ceramic chips being neatly stacked on felt in a quiet casino, extremely close and isolated. A sharp, woody ceramic clack with a short low knock right from the beginning and the tiniest tick as it settles. Clean, dry game UI foley with silence after the impact, no background, voices, ambience or music.

#### [Salon.wav](../Assets/Resources/Audio/Salon.wav)

48초 배경 연주. 앞뒤 25ms를 부드럽게 줄인 후 반복 경계를 확인.

> Original seamless instrumental background loop for an elegant 1930s ocean liner casino strategy game. Exactly sixteen bars of relaxed 4/4 small-combo lounge swing, 80 bpm. Intimate upright bass pulse, soft syncopated brushed snare and hi-hat, small warm felt piano chords and a restrained sparse vibraphone answering figure. Understated nocturnal, mysterious and sophisticated with a hint of playful tension. Open immediately on the downbeat, stay at a perfectly steady relaxed tempo, four bars in a mellow D minor tonality, four bars moving softly through related major colors, a subtle call-and-response, end on an unresolved turnaround which leads smoothly back to bar one. This is a gentle bed for the sound of dice. Consistent quiet energy, no ending, no dramatic build, no long intro, no fade-out, seamless loop point, clean stereo, no vocals, no speech, no ambient effects.
