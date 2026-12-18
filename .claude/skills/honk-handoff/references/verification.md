# 검증 방법과 한계

## 보관 자료

- [Probe.cs.txt](verification/Probe.cs.txt): Codex가 작성한 플레이 모드 검증 코드. Unity가 컴파일하지 않도록 `.txt`로 보관했다.
- [play25-results.txt](verification/play25-results.txt): 2026-12-19 02:16 마지막 실행 로그에서 `TEST` 줄만 추출한 결과. PASS 60, FAIL 0. 전체 로그에 컴파일 오류·예외 없음.
- 원본 임시 프로젝트는 `%TEMP%\HonkPlay-14a281d8-d040-4604-bdf6-56cf2c749e0c`이며 언제든 지워질 수 있다. 화면 캡처 PNG도 여기에만 있다.

Claude가 이어받을 때 `Assets/Honk`의 파일 해시를 비교했다. 스크립트·씬·HonkConfig·이미지는 검증한 복사본과 같다. 다른 것은 `README.md`와 `Net.mat`(색상 소수점 반올림 차이)뿐이다. Claude가 테스트를 다시 실행하지는 않았다.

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

- 인트로, 아무 키 시작, 시작 입력 소모, 일시정지, 3·2·1 재개, 홈, 종료
- 아이템 즉시 사용, 공통 잠금, 확성기, 옥수수 명중
- 도주 가속, 전력 질주 시작·취소·일시정지·만료, 거위 수레 점프(속도 5.75와 22)
- 가상 터치 입력: 좌우 탭, 위 스와이프, 슬롯, 설정 슬라이더·진동 토글, 설정값 유지

## 확인하지 않은 것

- 제출용 빌드 실행 파일, 실제 모바일 기기, 소리, 진동
- 처음부터 끝까지 사람이 플레이한 한 판과 난이도. 포획 화면은 거리를 강제로 0으로 만들어 확인했다.
- 60m 도주로 끝나는 판정과 화면, 농부의 건초 점프, 아이템 상자 줍기, 투망 빗나감
- 무작위 생성 패턴의 장시간 실행
