---
name: honk-handoff
description: HONK! 게임잼 Unity 프로젝트를 이어받거나 진행 상황, 구현 위치, 플레이 검증 및 제출 위험을 확인할 때 사용한다. 다른 Unity 프로젝트에는 적용하지 않는다.
---

# HONK! 이어받기

1. 프로젝트 루트의 `CLAUDE.md`와 [인수인계 기록](references/status.md)을 읽고 사용자의 최신 요청을 확인한다.
2. 루트에서 `git status -sb -uall`, `git log -1 --oneline`을 조회한다. `ProjectSettings/EditorBuildSettings.asset`, `Assets/Honk/Generated/HonkConfig.asset` 및 해당 작업의 실제 코드와 기록을 대조한다. 기록과 다른 점은 현재 파일을 우선한다.
3. 인수인계만 요청받았다면 현재 상태와 위험, 미확정 사항을 한국어로 짧게 전달하고 변경 없이 멈춘다. 개발 요청이 있으면 기존 구조에서 요청된 범위만 구현한다. 사용자가 불러준 원본 이미지나 현재 작업을 덮어쓰지 않는다.
4. 동작 변경 검증에는 [검증 방법](references/verification.md)을 참고한다. 임시 복사본 전용 검증 코드는 원본 프로젝트에서 실행하지 않는다.
5. 완료 보고에는 수정한 동작, 실제 통과한 검사, 미검증 환경, 임시로 선택한 수치를 구분한다. 추가 인수인계를 요청받으면 변경된 결정과 검증 결과를 기록에 반영한다.
