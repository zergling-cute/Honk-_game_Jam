# 검증 방법과 한계

## 보관 자료

- [Probe.cs.txt](verification/Probe.cs.txt): Codex가 작성하고 Claude가 지금 기능에 맞춰 넓힌 플레이 모드 검증 코드. Unity가 컴파일하지 않도록 `.txt`로 보관했다.
- [play-latest-results.txt](verification/play-latest-results.txt): 오프닝·끝 연출·결과 팝업·옷장·맵 스킨까지 반영한 코드의 마지막 실행에서 `TEST` 줄만 추출한 결과. PASS 212, FAIL 0. [play25-results.txt](verification/play25-results.txt)는 개편 전 기록(PASS 60)이다.
- 캡처 PNG와 임시 복사본은 세션 임시 폴더에만 있어 언제든 지워질 수 있다.

## 다시 실행하는 방법

원본 프로젝트에서 실행하지 않는다. Probe는 HonkConfig 값을 실행 중에 바꾸고, 끝나면 에디터를 종료한다.

1. 새 임시 폴더에 원본의 `Assets`, `Packages`, `ProjectSettings`를 복사한다. `Library`는 복사하지 않아도 되지만 첫 임포트가 오래 걸린다.
2. `Probe.cs.txt`를 복사본의 `Assets/Probe.cs`로 넣는다.
3. 아래처럼 실행한다. `-quit`은 붙이지 않는다. Probe가 스스로 종료한다.

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.9f1\Editor\Unity.exe" -batchmode -screen-width 540 -screen-height 960 -force-d3d11 -projectPath "<임시 복사본>" -executeMethod Probe.Begin -logFile "<임시 복사본>\play.log"
```

4. 로그에서 `TEST FAIL`이 없고 `TEST DONE 0`과 `TEST PASS quit stopped play`가 있는지 확인한다. 중간에 멈추면 FAIL 없이 끝날 수 있으므로 `TEST DONE`을 반드시 확인한다.

캡처 PNG는 복사본 루트에 생긴다. 오브젝트 이름(`Slot2`, `Pause` 등)과 private 메서드 이름에 의존하므로, 이름을 바꾸면 Probe도 고쳐야 한다.

## 확인한 범위

- 인트로(거위 등장), 시작 버튼으로만 시작(아무 키·빈 화면 무시), 일시정지, 3·2·1 재개, 홈, 종료
- 설정 토글 3개, 메인·일시정지 값 공유
- 아이템 즉시 사용, 공통 잠금, 투망 빗나감·명중, 확성기, 옥수수
- 상황별 이모티콘, 추격 게이지 간격·흔들림·바람선, 9:16 카메라와 HUD 위치(가로 640×480)
- 거위 모델 표시, 제자리 달리기, 수레 점프 날갯짓, 일시정지 중 날개 고정
- 로딩창 표시와 막대 차오름, 눈금 바 대칭, 정지 버튼 여백과 터치
- 뒤에 있을 때 표시 없음, 나란할 때 안 잡힘·외곽선·화살표, 닿으면 포획(옆에서·뒤에서)
- 도주·포획 결과(거리를 강제로 바꿔 확인), 가상 터치 입력
- 만화 세 컷·건너뛰기, 끝 연출 3D와 결과 그림·팝업, 스킨 선택·적용, 메뉴 화면의 카메라 배경색
- 무작위 요소(거위 회피·함정 가속·시작 연출·만화·끝 연출)는 기본 검사에서 끄고 전용 구간에서만 켠다

## 확인하지 않은 것

- 제출용 빌드 실행 파일, 실제 모바일 기기, 소리, 진동
- 9:16보다 긴 화면, 일시정지 화면의 맨 윗줄 1px
- 처음부터 끝까지 사람이 플레이한 한 판과 난이도
- 아이템 상자 줍기, 농부의 건초 점프, 무작위 생성의 장시간 실행
- 모바일 URP 설정에서의 외곽선, 화살표가 튀는 움직임(정지 화면만 확인)

검사 코드의 `Snap`은 캡처 동안 9:16 제한과 띠를 잠시 끈다(1600×900 캡처는 띠를 남긴다). 배치 실행의 화면 크기는 `-screen-width`와 관계없이 640×480이었다.
