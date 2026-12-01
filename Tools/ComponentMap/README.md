# 컴포넌트 지도 (ComponentMap)

게임 코드(`Project/Assets/Scripts`, `Tests/` 제외)를 Roslyn으로 읽어, 컴포넌트의 필드마다 세 축(누가 넣나, 누가 읽나, 판 중에 바뀌나)을 판정하고, 한 컴포넌트 안에서 필드끼리 판정이 다른 **섞인 컴포넌트**를 Markdown으로 낸다. 컴포넌트를 어떤 축으로 나눌지 정할 근거로 쓴다.

```sh
dotnet run --project Tools/ComponentMap
dotnet run --project Tools/ComponentMap -- --output 경로.md
```

- 결과는 기본으로 `Docs/ComponentMap/날짜-component-map.md`에 쓴다.
- 저장소 안 어디서 실행해도 된다. `CLAUDE.md`와 `Project/`가 있는 폴더를 저장소 루트로 찾는다.

## 필요한 것

- .NET SDK 10, Roslyn 4.3.0(분석기와 같은 버전)
- 정확한 해석을 위한 참조
  - Unity 에디터: `ProjectSettings/ProjectVersion.txt`의 버전으로 `Program Files/Unity/Hub/Editor/<버전>/Editor/Data/Managed`를 찾는다.
  - 패키지: `Project/Library/ScriptAssemblies`의 DLL(프로젝트 어셈블리 `QuietGrove*`는 빼고), `Project/Assets` 아래의 DLL
  - 참조를 못 찾거나 게임 코드 해석에 오류가 있으면 실행할 때와 결과 표 맨 위에 경고를 낸다. 해석하지 못한 곳은 표에서 빠진다.

## 함께 쓰는 곳

참조 도구(`Tools/ReviewReferences/`)가 `ProjectSource.cs`와 `AccessCollector.cs`를 링크해 같이 쓴다. 참조 도구는 `AccessCollector`의 `IsWriteTarget`, `IsCopyTarget`(`internal`)을 부른다. 이 둘이나 `ProjectSource`를 바꾸면 참조 도구도 빌드해 확인한다.

## 무엇을 세나

컴포넌트는 `QuietGrove.Components` 네임스페이스에서 이름이 `~Component`로 끝나는 struct다.

| 종류 | 표시 | 세는 식 |
|---|---|---|
| 읽기 | `읽` | 컴포넌트의 필드를 꺼낸다. `health.current` |
| 쓰기 | `쓰` | 저장된 컴포넌트의 필드나 전체에 값을 넣는다. 대입, `++`·`--`, `ref`·`out` 인자 |
| 넘기기 | `넘` | 필드를 꺼내지 않고 컴포넌트를 통째로 넘기거나 담는다. `in`·값 인자, 대입의 오른쪽, 반환, `ref` 지역 변수 |

- `a.b.c = 1`처럼 안쪽 필드에 쓰면 바깥 컴포넌트(`b`)도 쓰기로 센다. struct라 바깥 값도 바뀌기 때문이다.
- 복사본에 쓰는 것은 세지 않는다. 식의 맨 왼쪽이 값 지역 변수나 값 매개변수이고 중간에 배열이나 class를 거치지 않으면 복사본이다. 예: 설정값을 지역 변수로 복사해 강화 배율을 곱하는 코드는 원본을 바꾸지 않는다.
- `new X { field = ... }`의 필드는 새 값을 만드는 것이라 세지 않는다. 만든 값을 담는 대입(`entity.x = new X { ... }`)을 쓰기로 센다.
- `ref` 인자는 쓰기로 센다. 고치지 않는 `ref` 매개변수는 QG0022가 `in`으로 바꾸게 해서, `ref`로 넘기면 고친다고 본다.
- 위치는 코드가 있는 파일의 폴더(스크립트 루트 바로 아래)로 묶는다. 유틸리티 함수 안의 읽기는 그 함수를 부른 System이 아니라 `Utilities`로 센다.

## 필드 하나의 판정

| 축 | 값 | 기준 |
|---|---|---|
| 누가 넣나 | 에디터 / 코드 | 컴포넌트에 `[Serializable]`이 있고 필드에 `[NonSerialized]`가 없으면 에디터, 아니면 코드 |
| 누가 읽나 | Logic / View / 둘 다 / Core만 / 없음 | 필드를 읽는 곳이 `Systems`·`Utilities`면 Logic, `Presentation`·`UserInterface`면 View, 양쪽이면 둘 다. 둘 다 없고 `Core`에서만 읽으면 Core만 |
| 바뀌나 | 바뀜 / 안 바뀜 | `Systems`·`Utilities`에서 `~SpawnSystem.cs`가 아닌 곳이 필드에 쓰면 바뀜. `Core`의 쓰기(판 준비)는 넣지 않는다 |

- 필드 셋의 판정이 모두 같으면 섞이지 않은 컴포넌트, 하나라도 다르면 섞인 컴포넌트다.
- 컴포넌트를 통째로 바꾸는 곳(대입, `ref` 인자)은 어느 필드가 바뀌는지 알 수 없어 필드 판정에 넣지 않고 "통째로 바뀌는 곳"으로 따로 적는다. `ref`로 받은 함수가 필드를 고치면 그 줄에서 필드 쓰기로 세진다.

## 결과의 모양

- 섞인 컴포넌트: 섞인 축, 필드별 판정 표, 근거(필드를 읽는 파일과 바꾸는 파일)
- 섞이지 않은 컴포넌트: 판정 조합별로 이름을 모은 표
- 통째로 바뀌는 곳이 있는 컴포넌트

## 한계

- 리플렉션이나 문자열로 접근하는 곳(테스트의 `PrivateFieldAccess` 등)은 잡지 못한다.
- 필드를 꺼내 다른 곳에 옮겨 담기만 해도 읽기로 센다. 예: `ProjectileHitSystem`이 `projectileView.hitEffectIndex`를 꺼내 View용 기록에 담는 것은 판정에 쓰지 않지만 Logic의 읽기로 나온다. 읽는 쪽이 "둘 다"로 나오면 접근 위치에서 실제로 무엇에 쓰는지 확인한다.
- 배열 필드의 내용이 바뀌는 것은 놓친다. 배열은 참조라 `agent.pathCorners`를 함수에 넘겨 내용을 채우면 넘기기로만 보인다. 예: `NavigationAgentComponent.pathCorners`는 실제로는 바뀌지만 "안 바뀜"으로 나온다.
- `Core`(World·App)는 Logic과 View 사이를 잇는 곳이라 읽는 목적이 갈린다. 예: `GameProgressSingletonComponent.enemyLevel`은 System에 넘기려고, `score`는 UI에 넘기려고 읽는데 둘 다 "Core만"으로 나온다.
- 배열 원소를 값으로 꺼낸 복사본을 고친 뒤 다시 배열에 넣는 코드는 놓친다(엔티티 칸 단위로 다시 넣으면 컴포넌트 쓰기로 보이지 않는다). 이 프로젝트는 QG0020이 배열 원소를 `ref`로 다루게 해서 드물다.
