# _Prototype

실험·검증용 공간입니다. 출시 빌드에는 들어가지 않습니다.

## 규칙
- `_Prototype` → `_Project` 참조: 가능
- `_Project` → `_Prototype` 참조: **금지** (asmdef로 막혀 있어 컴파일 에러가 남)
- `Game.Prototype` 어셈블리는 에디터와 Development 빌드에서만 컴파일됩니다.
- 프로토타입 씬은 Build Settings에 넣지 않습니다.
- 개인 테스트 씬: `_Prototype/Scenes/<이름>_Test.unity`

## 메인으로 승격할 때
1. 검증된 기능은 `_Project`로 **정리해서 다시 작성**합니다(그대로 복사하지 않기).
2. 에셋을 옮길 때는 반드시 Unity 에디터 안에서 드래그합니다(GUID 유지).
3. 네임스페이스를 `Game.Prototype` → `Game`으로 바꿉니다.

지금 동작하는 기능의 목록과 책임 구분은 저장소 루트의 `Docs/프로토타입_기능명세.md`에 있습니다.
