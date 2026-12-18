# Honk! UI 이미지 생성 프롬프트 (ChatGPT / Gemini 용)

게임 안의 기본 그림은 코드로 그린 것입니다. 더 예쁜 이미지로 바꾸고 싶으면
아래 프롬프트로 ChatGPT(이미지 생성)나 Gemini에서 이미지를 뽑아 `HonkArt` 에셋에 넣으세요.

## 사용 순서

1. 아래 **공통 스타일**을 먼저 붙여 넣고, 이어서 원하는 아이콘 줄의 프롬프트를 붙여 넣습니다.
   한 대화에서 여러 장을 이어서 뽑으면 그림체가 잘 맞습니다.
2. 결과를 PNG로 저장합니다. 배경이 투명하지 않으면 "make the background transparent"라고 한 번 더 요청하세요.
3. Unity에서 PNG를 `Assets/Honk/Art/` 아래에 넣고, 인스펙터에서 **Texture Type → Sprite (2D and UI)** 로 바꾼 뒤 Apply.
4. 메뉴 **Honk > Select Art Set** → 표의 **HonkArt 칸**에 끌어다 넣습니다. Play를 누르면 바로 바뀝니다.

## 공통 스타일 (매번 먼저 붙여 넣기)

화풍: 말랑한 점토/비닐 장난감 느낌의 3D 렌더, 외곽선 없음, 부드러운 조명. UI는 나무 간판 + 쇠 리벳.
최신 정리본(스타일 레퍼런스 이미지, 3D 모델 3면도 프롬프트 포함)은 Claude 문서 "Honk! UI 이미지 생성 프롬프트"에 있습니다.

```
Create a single game asset for a cute mobile runner game called "Honk! Runaway Goose" about a farmer chasing an escaped goose.
Style: stylized 3D render like a soft clay / vinyl toy, rounded chunky shapes, smooth matte surfaces with subtle texture,
soft warm studio lighting, gentle ambient occlusion, no outlines, bright cheerful farm colors (Pixar-like casual mobile game look).
No text, no letters, no words, no watermark. Centered with a small margin, square 1:1, transparent background, 1024x1024.
Goose: plump round white goose with a small fluffy tuft on its head, big glossy dark-brown eyes, large orange beak,
orange webbed feet, a red bandana tied around its neck.
Farmer: stocky man with a big brown mustache and bushy eyebrows, wide straw hat with a red band,
red plaid shirt with rolled sleeves, yellow neckerchief, blue denim overalls, brown leather belt with a pouch,
brown work gloves and brown boots.
```

UI 버튼/패널일 때 추가:

```
UI style: chunky wooden frame with rounded corners and silver metal rivets in the corners, cream parchment inner panel,
glossy yellow or green candy-like buttons, white icon symbols with a soft brown outline, slight drop shadow.
```

## 아이콘 목록

| HonkArt 칸 | 쓰이는 곳 | 프롬프트 (공통 스타일 뒤에 붙이기) |
| --- | --- | --- |
| gooseIcon | 거리 게이지, 알림 | A white goose seen from the side, running happily to the right. |
| farmerIcon | 거리 게이지, 결과 화면 | Front view of the farmer's smiling face with rosy cheeks, straw hat. |
| angryFarmerIcon | 확성기 사용 (왼쪽 위) | The farmer furious with a bright red face, angry eyebrows, steam puffs from his head, shouting into a yellow megaphone held at his mouth. |
| gooseSurprisedIcon | 확성기에 놀람 (오른쪽 위) | Front view of the goose's head, shocked with huge round eyes and an open beak, a sweat drop. |
| gooseDroolIcon | 옥수수 던짐 (오른쪽 위) | Front view of the goose's head drooling, happy closed eyes, blushing cheeks, a drop of drool under its beak, craving corn. |
| gooseNettedIcon | 투망 명중 (오른쪽 위) | Front view of the goose's head trapped behind a brown fishing net, grumpy pouting face. |
| gooseMockIcon | 투망 빗나감 (오른쪽 위) | Front view of the goose laughing mockingly, squinting eyes, wide open beak, tear of laughter, pointing with one wing. |
| gooseFeatherDropIcon | 거위가 깃털 떨어뜨림 (오른쪽 위) | Front view of the goose winking and sticking its tongue out teasingly, white feathers scattering around it. |
| farmerDizzyIcon | 장애물 충돌 (왼쪽 위) | The farmer's face dizzy with spiral eyes, wobbly mouth, three yellow stars circling above his straw hat. |
| farmerMudIcon | 진흙 밟음 (왼쪽 위) | The farmer stuck in a brown mud puddle up to his boots, arms flailing for balance, worried face, sweat drop, mud splashes. |
| farmerFeathersIcon | 깃털 밟음 (왼쪽 위) | The farmer buried in a pile of white feathers, only his head and one waving hand sticking out, embarrassed smile. |
| netIcon | 아이템 (투망) | A round fishing net with a wooden handle. |
| megaphoneIcon | 아이템 (확성기) | A yellow megaphone pointing right with sound waves. |
| cornIcon | 아이템 (옥수수) | A yellow corn cob with green husk leaves. |
| featherIcon | 예비 | A single white feather. |
| starIcon | 결과 화면 별 | A shiny yellow star. |
| checkIcon | 결과 (잡음) | A thick green check mark. |
| crossIcon | 결과 (놓침), 실패 | A thick red X mark. |
| hourglassIcon | 도망 게이지, 재사용 대기 | A wooden hourglass with yellow sand. |
| lightningIcon | 거위 도망 알림 | A yellow lightning bolt. |
| restartIcon | 다시 하기 버튼 | A white circular refresh arrow. |
| tapIcon | 시작 화면 | A cartoon finger tapping with ripple circles. |
| swipeIcon | 시작 화면 (좌우 이동) | A white double-headed left-right arrow. |
| jumpIcon | 시작 화면 (점프) | A white upward arrow. |
| hayIcon | 시작 화면 (점프 장애물) | A rectangular hay bale with two brown bands. |
| settingsIcon | 오른쪽 위 설정 버튼 | A light grey gear. |
| resumeIcon | 설정창 이어하기 | A white play triangle. |
| soundOnIcon | 설정창 소리 켬 | A white speaker with sound waves. |
| soundOffIcon | 설정창 소리 끔 | A white speaker with a red X. |
| homeIcon | 설정창 처음 화면 | A white house with a brown door. |
| logo | 시작 화면 로고 | (예외: 글자 로고) The word "HONK!" as a bold playful orange cartoon logo with a goose footprint as the exclamation mark dot. |

## 팁

- 캐릭터 그림(농부, 거위 표정)은 한 대화에서 먼저 `gooseIcon`, `farmerIcon`을 뽑고
  "use exactly the same character design as before"를 붙이면 얼굴이 일정하게 나옵니다.
- 화면에서 원 배경 위에 올라가므로, 그림이 꽉 차지 않게 가장자리에 약간 여백이 있는 편이 좋습니다.
- 3D 모델(농부, 거위, 장애물)은 이미지가 아니라 FBX/프리팹으로 `HonkArt`의 3D 칸에 넣습니다.
