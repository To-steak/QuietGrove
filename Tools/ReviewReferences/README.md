# 참조 찾기 (ReviewReferences)

리뷰 에이전트가 바뀐 코드를 쓰는 곳을 찾는 도구다. 게임 코드(`Project/Assets/Scripts`, `Tests/` 제외)를 Roslyn으로 해석해, 이름이 아니라 의미 모델이 가리키는 심볼로 참조를 찾는다. 결과는 표준 출력에 JSON 하나로 낸다.

- 이유: 문자열 검색(Grep)은 이름이 같은 다른 필드(`HealthComponent.current`와 `ArmorComponent.current`)를 섞고, `ref` 별칭이나 인터페이스를 거친 호출을 놓친다.

```sh
# 리뷰 전에 한 번 빌드한다 (스킬 /review-to-issues의 2단계)
dotnet build Tools/ReviewReferences

# 바뀐 심볼과 그 참조
dotnet run --no-build --project Tools/ReviewReferences -- diff --base <커밋> --commit <커밋> [--files <경로...>]

# 심볼 하나의 참조 (한 단계 더 따라갈 때)
dotnet run --no-build --project Tools/ReviewReferences -- refs --at <경로>:<줄> --name <이름>
```

- 저장소 안 어디서 실행해도 된다. `CLAUDE.md`와 `Project/`가 있는 폴더를 저장소 루트로 찾는다.
- 코드는 작업 트리에서 읽는다. `diff`의 `--commit`은 작업 트리와 같은 커밋이어야 줄 번호가 맞는다.
- `--no-build`로 부른다. 이유: 리뷰 에이전트 여럿이 동시에 빌드하면 같은 `obj/`에 겹쳐 쓴다.

## 필요한 것

- .NET SDK 10, Roslyn 4.3.0(분석기와 같은 버전), Git
- 게임 코드를 읽는 방법(Unity·패키지 참조 DLL 찾기)과 읽기·쓰기 판정은 컴포넌트 지도의 `ProjectSource.cs`, `AccessCollector.cs`를 링크해 같이 쓴다. 참조를 못 찾으면 결과의 `warnings`에 나온다(`Tools/ComponentMap/README.md`의 "필요한 것").

## 인자

| 명령 | 인자 | 뜻 |
|---|---|---|
| `diff` | `--base`, `--commit` | `git diff --unified=0 base commit`의 바뀐 줄을 읽는다 |
| | `--files` | 볼 파일. 없으면 diff 전체 |
| `refs` | `--at 경로:줄` | 심볼이 있는 줄. 경로는 저장소 루트 기준, 줄은 1부터 센다 |
| | `--name` | 그 줄에 있는 심볼 이름. 생성자는 타입 이름이다 |

- 심볼을 위치로 가리키고 열은 받지 않는다. 이유: 이름만 받으면 이름이 같은 다른 심볼과 섞이고, 열까지 받으면 에이전트가 세다 틀리기 쉽다. 줄과 이름이면 한 심볼로 정해진다.
- 한 줄에 이름이 같은 심볼이 여럿이면(예: `Foo(Foo foo)`) 오류와 함께 후보를 낸다.
- `refs`는 한 단계만 낸다. 더 따라가려면 참조의 `member.at`과 `member.name`을 다시 `refs`에 넣는다. 이유: 필요한 곳만 따라가서 결과가 작다(LSP의 호출 계층과 같은 방식).

## 바뀐 심볼을 고르는 법 (`diff`)

- 바뀐 줄마다 그 줄을 품은 가장 안쪽 선언(타입, 메서드, 프로퍼티, 필드의 변수 하나, enum 값)을 바뀐 심볼로 센다. 선언의 범위는 바로 위의 주석부터 끝까지다. 지역 함수는 바깥 메서드의 일부로 본다.
- 줄이 지워지기만 한 곳은, 지워진 자리의 앞뒤 줄을 함께 품은 선언이 바뀐 것으로 본다.
- `signatureChanged`: 바뀐 줄이 선언의 시그니처(특성부터 본문, 접근자, 초기값 앞까지)에 걸리면 true다. 부르는 쪽이 깨질 수 있는 변화다.
- 바뀐 심볼은 500개까지 참조를 찾고, 넘는 것은 `truncatedSymbols`에 이름만 둔다.
- 지워진 파일은 `deletedFiles`, 게임 코드가 아닌 파일(테스트, `.asmdef` 등)은 `skippedFiles`에 둔다.

## 참조의 종류 (`kind`)

| 값 | 뜻 |
|---|---|
| `read` | 값을 꺼낸다 |
| `write` | 값을 넣는다. 대입, `++`·`--`, `ref`·`out` 인자. `a.b.c = 1`이면 `b`도 쓰기다(struct라 바깥 값도 바뀐다) |
| `copyWrite` | 복사본에 쓴다. 맨 왼쪽이 값 지역 변수나 값 매개변수이고 중간에 배열이나 class를 거치지 않는다. 저장된 값은 바뀌지 않는다 |
| `pass` | struct를 필드를 꺼내지 않고 통째로 넘기거나 담는다(`in`·값 인자, 대입·초기값의 오른쪽, 반환, `ref` 지역 변수). 메서드를 호출하지 않고 이름으로 넘기는 것도 여기다 |
| `call` | 메서드, 생성자, 이벤트를 부른다 |
| `type` | 타입 이름으로 쓴다 |

- 쓰기와 복사본 판정은 컴포넌트 지도와 같은 코드다. 컴포넌트 지도는 복사본 쓰기를 세지 않지만, 이 도구는 `copyWrite`로 낸다. 이유: 저장된 값을 바꾸려다 복사본에 쓰는 것은 리뷰가 찾을 버그의 단서다.
- `through`: 인터페이스 멤버나 base 멤버를 거쳐 닿은 참조면 그 멤버다. 예: `IReadOnlyComponentArray<T>.TryGetIndex`로 부른 곳은 `ComponentArray<T>.TryGetIndex`의 참조로 나오고 `through`가 `IReadOnlyComponentArray<T>.TryGetIndex`다.

## 한계

- 리플렉션, 문자열, 에디터에서 연결한 참조(씬, 프리팹, UnityEvent)는 잡지 못한다.
- 연산자 오버로드와 `foreach`, 분해 같은 암시적 호출은 찾지 않는다.
- 해석 오류가 있는 곳은 심볼을 정하지 못해 빠질 수 있다. 결과의 `warnings`에 오류 수가 나온다.
- 인터페이스·가상 멤버를 대상으로 찾으면 그 멤버를 부른 곳만 나오고, 구현과 재정의는 나오지 않는다.
