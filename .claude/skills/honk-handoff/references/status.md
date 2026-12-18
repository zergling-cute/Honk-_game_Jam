# HONK! 인수인계 기록

기록 시점: 2026-12-19, 커밋 `b96dcaa`(새 메인·로딩창, 닿아야 잡히는 포획) 직후.

## 처음 1분에 확인할 것

- 로컬 원본은 `C:\Users\123\Documents\GitHub\Honk-_game_Jam`이다. 한 단계 위인 GitHub 폴더와 구분한다.
- 작업 브랜치는 `honk-prototype`이고 `origin/honk-prototype`에 푸시한다. `main`(`8d75739`)은 팀 공용이라 건드리거나 병합하지 않는다. 팀원마다 독자 빌드로 작업한다.
- 빌드 목록에는 `Assets/Scenes/HonkPrototype.unity` 하나만 있다. 빌드 프로필의 씬 목록 Override는 모두 꺼져 있었다. 제출용 빌드는 아직 한 번도 만들지 않았다.
- 씬은 이미 있다. README의 패키지 가져오기·`Honk > Build Prototype Scene` 절차를 반복하지 않아도 된다. 생성기는 기존 씬·생성 리소스를 덮어쓴다.
- Unity 에디터가 열린 상태에서 씬이나 설정 파일을 밖에서 고치면, 에디터가 예전 내용으로 덮어쓸 수 있다. 외부 수정 알림이 뜨면 Reload한다.

## 사용자가 정한 방향

- 농부가 도망가는 거위를 잡는 세로형 러너. 짧은 심사 시간 안에 추격·회피·아이템의 재미가 드러나는지가 최우선이다. **5분은 심사 시간**이다. 300초 종료 조건은 없다.
- 플레이어에게 단어와 설명 문장을 띄우지 않는다. 사용자 제공 로고, 숫자, 단축키, 아이콘, 외침 기호는 허용한다. 코드 변수·로그·Inspector 설명은 유지한다.
- 사용자가 준 원본 그림·모델·이모티콘을 우선 쓴다.
- 개발자 분담과 최종 플랫폼은 미정이다. 점수 오브젝트·시간 보너스·최고 기록은 구현 요청 전까지 보류한다. 내부 `Stars`와 `parTime`은 남아 있다.
- 실제 사운드·진동·설정 영구 저장은 아직 만들지 않았다. **다음 작업은 사용자 새 지시를 기다린다.**

## 실행 및 코드 지도

Unity `6000.3.9f1`, URP `17.3.0`, Input System `1.18.0`, uGUI. 아래 C# 파일은 별도 명시가 없으면 `Assets/Honk/Scripts/`에 있다.

| 영역 | 파일 및 현재 동작 |
|---|---|
| 씬 | 루트 Sun, Main Camera, HonkGame, Farmer, Goose, Templates (inactive). HUD·경로·거위 모델은 실행 중에 생긴다. 편집 화면의 Goose에는 그물과 별(꺼짐)만 있어 거위가 보이지 않는다. |
| 진행 | `GameManager.cs`, `HonkTypes.cs`. Ready → Intro → Playing → Caught / Escaped. 농부와 거위 속도 차이를 누적한다. 시작 간격 30, 75 이상 도주(`escapeDistance`). 거리는 0 아래로 내려가지 않는다. 포획 규칙은 아래 행. |
| 포획 | 거리 1 이하(`GameManager.RowReach`, `SideBySide`)를 사용자는 "가로 라인이 같다"고 부른다. 세로 차선이 아니다. 나란하기만 해서는 잡히지 않고, 좌우 간격이 레인 폭의 절반 미만(몸이 닿음)이어야 잡힌다. 같은 차선에서 뒤따라 붙어도 닿은 것이다. 나란한 동안 거위 외곽선이 노랑·주황으로 반짝이고(`GooseModel.Glow`, `Resources/Goose/GooseOutline.shader`, FBX Read/Write 필요) 머리 위에서 화살표가 튄다(`HonkHUD.UpdateCatchArrow`). |
| 입력 | `SwipeInput.cs`, `FarmerController.cs`. 게임 시작은 메인의 시작 버튼으로만 한다(아무 키·빈 화면 탭은 무시). 메인 Esc는 설정. 좌우 화면 탭·스와이프, A/D·방향키로 한 칸 이동. 위 스와이프·W·Space·↑ 점프. 슬롯 터치·숫자 1/2/3·숫자패드 즉시 사용. |
| 월드 | 레인 클래스는 `HonkLanes`(파일 `HonkTypes.cs`). 5레인 중앙 인덱스 2. `TrackSpawner.cs`가 도로·울타리·차선·장애물·아이템을 만들고 정리한다. `FollowCamera.cs`가 화면비와 레인 폭에 맞춘다. |
| 장애물 | `Obstacle.cs`, `TrackSpawner.cs`, `GooseAI.cs`. 건초 점프, 농부는 수레를 옆으로 피함. 진흙·깃털 감속. 거위는 수레를 점프로 넘으며 날개를 세 번 퍼덕인다. |
| 아이템 | `ItemSystem.cs`, `ItemProjectile.cs`, `ItemPickup.cs`. 투망과 옥수수만 투사체. 비행 중 전체 입력 차단. 명중 후 공통 잠금과 개별 쿨타임은 독립적이다. 투망만 빗나갈 수 있고(`OnMiss`) 공통 잠금이 없다. 확성기는 즉시 적용, 확성기 멈칫은 0.75초. 옥수수는 거위를 농부 쪽으로 한 차선만 당겨 먹게 한다(`GooseAI.CornLane`). |
| 거위 행동 | `GooseAI.cs`. 일반 도주 가속과 확률 질주는 별개다. 질주 중 명중하면 즉시 취소한다. 감속·스턴·먹기·유인·전체 잠금 중 새 질주를 시작하지 않는다. |
| 거위 모델 | `GooseModel.cs`, `Resources/Goose`(FBX·PNG·머티리얼). Mixamo 달리기를 Legacy로 재생하며 전진 이동은 고정한다. 배율 6, 뒤로 0.6 당겨 그물 중심에 맞춘다. 재생 속도는 질주 2.2, 감속 0.8, 평소 1.4(임시값). 날갯짓은 팔 뼈를 돌린다. 도형 거위는 씬과 생성기에서 삭제했다. 농부는 `FarmerModel.cs`가 `Resources/Farmer`(FBX·PNG·머티리얼)를 `Farmer/Visual`에 붙인다. 도형 농부는 씬·생성기·재질에서 삭제했다. 배율 2.9, 위로 0.14. 달리기 속도는 이동 속도를 따르고 넘어지거나 멈추면 정지한다. 점프 전용 동작은 없다. |
| 생성 도구 | `Assets/Honk/Editor/HonkSceneBuilder.cs`. 씬 재생성이 필요할 때만 사용한다. |

## 화면과 UI (`HonkHUD.cs`)

코드로 화면을 만든다. 기준 1080×1920, CanvasScaler는 Expand.

- **9:16 고정** — `ApplyLayout()`이 카메라 `rect`와 HUD를 가운데 9:16 영역에 맞추고 남는 곳은 남색 띠(`FrameBar`)로 가린다.
- **메인** — `Resources/Title`의 `TitleBackground.png`(새 배경 그림) 위에 `TitleLogo.png`(거위 없는 로고)와 버튼 3개를 얹는다. 버튼은 `StartBase`·`SettingsBase`·`ExitBase` 판 위에 같은 이름의 `Icon` 그림이다. 시작하면 0.15초에 `TitleGoose.png`가 튀어나온다. `HonkConfig.introHonk`에 클립을 넣을 수 있다. `HonkOpen.png`·`HonkClosed.png`는 더 쓰지 않지만 남아 있다.
- **로딩** — 시작 후 1.15초부터 2초(`GameManager.LoadingDuration`, 임시값) 동안 `Loading*.png`로 채워지는 막대와 달리는 농부·거위를 보여 주고 게임을 시작한다. 결과 화면의 다시하기에는 나오지 않는다. 실제 불러오기가 아닌 연출이다.
- **설정** — 메인과 일시정지에서 같은 컨트롤을 쓴다. 메인에서는 `Settings.png`(흐리고 어두운 메인 화면)를 깔고, 인게임에서는 끄고 반투명 막 너머로 멈춘 게임을 보여 준다. 패널은 `Resources/Title/Set`의 부품을 `BuildSettingsPanel()`이 조립한다. 효과음·배경음·진동 모두 토글(모양만, 값은 실행 중 유지). `ToggleOff.png`는 초록 속판을 갈색으로 바꿔 만든 것이다. 인게임 정지 버튼은 메인의 설정 버튼 그림이며 오른쪽 위에 있다.
- **일시정지** — 설정 패널 아래에 홈·계속하기(▶)·나가기를 나무 버튼(`SettingsBase`/`ExitBase` + `HomeIcon`·`StartIcon`·`ExitIcon`)으로 둔다. `HomeIcon.png`는 `Pause.png`의 집을 오린 것이다. ▶·X·Esc로 닫으면 3·2·1 후 재개한다.
- **거리 게이지** — 반투명 눈금 바(`BuildTrack`, 눈금 13개, 가운데가 길다) 위에 농부와 거위 얼굴이 있다. 둘 사이 간격(90~560)이 추격 거리이고, 앞뒤로 엎치락뒤치락하며 뛴다. 따라붙는 쪽 뒤에 바람선이 생긴다. 게임 속 속도 규칙은 바꾸지 않았다.
- **아이템 사용 표시** — 아이템을 쓰면 화면 가운데에 아이템+모래시계, 쿨타임·잠금 중에 누르면 아이템+X가 0.9초(임시값) 뜬다. `ItemSystem.OnUsed`/`OnBlocked`, `HonkHUD.BuildItemPopup`, `Resources/ItemUse`. 보유 0개만인 경우에는 뜨지 않는다.
- **팀원 브랜치에서 옮긴 것** (`origin/main` ea568ae 기준, 병합하지 않고 그림은 복사·코드는 다시 작성) — 시작 버튼을 누르면 만화 세 컷(`showComic`, 눌러서 넘김·»건너뛰기) 뒤 로딩. 끝 연출은 거위 쪽으로 도는 카메라 → 결과 그림 → 2.2초 뒤 팝업(성공 여부·시간·거리·다시하기·홈, `Resources/Popup`)(`catch/escapeSceneTime` 0이면 끔). 결과창·옷장은 9:16 영역 안에 그린다. 시작 연출 뒤 첫 장애물은 45m 앞(`TrackSpawner.ResumeAhead`). 메뉴·결과 화면에서는 카메라 배경색을 테두리 색으로 바꿔 에디터에서 보이던 맨 윗줄 1px 하늘색을 숨긴다(`UpdateBackdrop`). 옷장은 시작 버튼 오른쪽, 농부·거위 2종(`Resources/Skins`, `HonkSkins`). 관련 코드 `HonkHUD.Story.cs`.
- **바닥 그림** — `Resources/Ground`의 `Sand`(길), `Grass1`·`Grass2`(풀밭, 길 조각 20마다 번갈아). 그림이 없으면 단색 재질 그대로다(`TrackSpawner.StyleGround`).
- **아이템 그림** — `Resources/Items`의 `Net`·`Megaphone`·`Corn.png`(`ItemArt.cs`). 아이템 버튼, 날아가는 투망·옥수수, 길 위 아이템이 같이 쓴다. 거위에 씌워진 그물은 3D 메시 그대로다.
- **아직 코드 도트인 것** — 거위 머리 위 별·하트·화살표, 번개, 홈·다시하기 버튼(`Symbol()` 함수). 잡기 화살표는 `ArrowSprite()`가 코드로 그린다. 결과 화면의 홈·다시하기 버튼은 그대로다.

### 이모티콘 (`Assets/Honk/Resources/Emoji`)

같은 이름의 PNG로 덮어쓰면 그림만 바뀐다.

| 파일 | 쓰는 곳 |
|---|---|
| `gauge_farmer` / `gauge_goose` | 거리 게이지(전신 달리기) |
| `farmer_smiling` | 잡기 성공 결과 |
| `goose_running` | 전력 질주(좌우 반전) |
| `goose_laughing` | 놓침 결과, 투망 빗나감 |
| `goose_teasing` | 투망 빗나감(`goose_laughing`과 번갈아, 1.7초) |
| `goose_surprised` / `goose_caught` / `goose_corn` | 확성기 / 투망 명중 / 옥수수 유인 (오른쪽) |
| `farmer_megaphone` | 확성기 사용 (왼쪽) |
| `farmer_dizzy` / `farmer_mud` / `farmer_feathers` | 건초·수레 충돌 / 진흙 / 깃털 (왼쪽, `OnTripped`) |

## 현재 밸런스 기준

숫자는 테스트용이다. `Assets/Honk/Generated/HonkConfig.asset`의 직렬화 값이 기준이며, 코드 기본값만 바꾸면 반영되지 않을 수 있다.

| 항목 | 값 |
|---|---|
| 농부 | 속도 12, 레인 폭 2.5, 이동 0.15초, 점프 높이 1.6·0.6초 |
| 거위 | 초기 11.9, 경과 초당 +0.03, 무피격 5초 후 농부보다 최소 +5.5. 시작 30, 75에서 도주 |
| 거위 회피 | 거리 8 이하이고 농부와 같은 차선이면 0.6초마다 60% 확률로 옆 차선. 투망·옥수수에 걸린 동안은 안 피함 |
| 시작 연출 | 게임 시작 직후 3초 동안 거위가 추격 거리 3.5에서 30까지 점점 달아난다(`getawayDuration`·`getawayFrom`, 0초면 끔). 그동안 농부 조작·거위 차선 이동·장애물·아이템·질주·잡기·시간 없음. 끝나면 80 앞부터 장애물 생성 |
| 함정 가속 | 건초·수레를 넘을 때마다 +0.5, 최대 +3. 투망·확성기·옥수수에 맞을 때마다 0. 판마다 초기화, 방해 중에는 적용 안 함. 진흙·깃털은 거위에게 영향 없음 |
| 옥수수 | 먹는 시간 0.3초(`cornEatTime`), 차선 고정 2.5초 |
| 전력 질주 | 거위 머리 위 게이지가 2초 동안 차면 1.35초 동안 농부보다 최소 +10. 방해 중에는 안 차고 아이템을 맞히면 0부터. `sprintChance`는 0이면 끔(확률 아님) |
| 장애물 | 줄 간격 8~11, 칸마다 생성 확률 0.52(건초·수레는 한 줄 최대 2개) |, 최대 3개, 명중 후 공통 잠금 3초 |
| 1 투망 | 도착 시 같은 레인만 명중. 3초간 속도 50%, 개별 대기 1초 |
| 2 확성기 | 즉시 1.5초 스턴, 개별 대기 6초 |
| 3 옥수수 | 발사 레인으로 2.5초 유인, 먹기 0.6초에 레인 이동 시간 추가, 개별 대기 1초 |

## 남은 위험과 미확정

- **닿아야 잡히는 방식의 난이도** — 사람이 플레이해 확인하지 않았다. 거위가 더 빠르면(도주 가속·질주) 나란한 시간이 짧다. 조정 후보는 `RowReach`.
- **외곽선** — 스텐실을 쓴다. PC 배치 실행에서만 확인했고 모바일 URP 설정·실제 기기에서는 확인하지 않았다.
- **한 판 길이 (계산값, 플레이 측정 아님)** — 아이템을 안 쓰면 무충돌이어도 약 10초에 놓친다(질주 2초 충전, 도주 75). 거위 회피까지 더해 포획 난도가 높다. 조정 후보는 `sprintInterval`, `sprintLead`, `breakawayLead`, `escapeDistance`, `dodgeChance`, `startingCharges`.
- **게임 속 러버 밴딩** — 거리에 따라 거위 속도를 바꾸는 방식은 제안만 했고, 요청받지 않아 넣지 않았다.
- **생성 패턴** — 한 줄의 건초·수레는 최대 2개라 최소 3레인은 지나갈 수 있다. 진흙은 이 제한에 포함되지 않는다.
- **PC 빌드 창** — 기본 크기가 1024×768 가로다. 게임은 가운데 9:16으로 나오고 좌우에 띠가 생긴다. 최종 플랫폼은 미정이다.
- **검증** — 임시 복사본 플레이 모드 검사  통과. 소리·진동·실제 기기·배포 빌드는 확인하지 않았다. [검증 방법과 한계](verification.md) 참고.
