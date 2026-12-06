# CLAUDE.md

## 프로젝트 값
`.claude/rules/`의 규칙은 프로젝트에 묶이지 않은 원칙만 담는다. 이 프로젝트에서의 구체 값은 여기에 둔다.

- 엔진: Unity 6 (6000.3.11f1), URP, Input System. 타겟 플랫폼은 PC다.
- Unity 프로젝트 루트: `Project/`
- 스크립트 루트: `Project/Assets/Scripts/`
- 어셈블리·네임스페이스 접두사: `QuietGrove`
- 분석기 경고 코드 접두사: `QG` (`QG0001`)
- Fixed Timestep: 0.02초 (50Hz)
- 외부 에셋(환경, 캐릭터, 몬스터 등)은 `Project/Assets/Local Assets/`에 두고 git이 무시한다. 저장소가 공개라 재배포할 수 없는 에셋을 올리지 않는다.
- 외부 패키지 참조: DOTween(무료판)이 `Assets/Plugins/Demigiant/DOTween/`에 있고, 모듈 어셈블리 이름은 `DOTween.Modules`다. 어느 프로젝트 어셈블리가 무엇을 참조하는지는 어셈블리를 만들 때 여기에 적는다.
  - `QuietGrove.Presentation`: `DOTween.Modules`
  - `QuietGrove.UserInterface`: `UnityEngine.UI`, `Unity.TextMeshPro`, `DOTween.Modules`
  - `QuietGrove.Core`: `Unity.InputSystem`
  - `QuietGrove.Tests.EditMode`: `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll`
  - `QuietGrove.Tests.PlayMode`: `UnityEngine.TestRunner`, `Unity.Cinemachine`, `Unity.InputSystem`, `nunit.framework.dll`
  - 나머지 어셈블리는 외부 패키지를 참조하지 않는다. `DOTween.dll`은 Unity가 자동으로 참조해서 적지 않는다.

단어표: 코드에서 부르는 말이다. 새 개념이 생기면 사용자와 정해 더한다.

| 단어 | 뜻 |
|---|---|
| `Move` | 위치를 옮기는 일 |
| `Velocity` | 방향이 있는 지금 속도 (m/s) |
| `Speed` | 방향이 없는 빠르기 설정 |
| `Facing` | 바라보는 방향 (값) |
| `Turn` | 바라보는 방향을 바꾸는 일 |
| `Run` | 걷기보다 빠르게 옮기는 일 |
| `Fall` | 아래로 떨어지는 일 |
| `Landing` | 떨어지다가 땅에 닿아 서는 일 |
| `MoveLock` | 정해진 틱 동안 움직이지 못하는 일 |
| `Ground` | 발아래의 땅 |
| `Walkable` | 걸을 수 있는 (턱 높이와 경사의 조건) |
| `Terrain` | 땅과 장애물 전체 |
| `Model` | 엔티티를 보여 주는 화면 오브젝트 |
| `CameraTarget` | 카메라가 따라가는 대상 (화면 오브젝트) |
| `Footstep` | 걸을 때 발이 땅에 닿는 일 |
| `PaintedLayer` | Terrain에 칠한 레이어 (Unity의 `TerrainLayer`). 물리 레이어인 `TerrainLayerSingletonComponent`와 다르다 |
| `SpringBone` | 몸을 따라 늦게 흔들리는 본 (머리카락, 리본) |
| `SpringBoneChain` | 뿌리부터 끝까지 이어진 SpringBone 한 가닥 |
| `ChainCurve` | SpringBoneChain의 뿌리(0)부터 끝(1)까지 본마다 수치에 곱하는 곡선 |
| `RestPose` | 흔들림을 넣기 전, 애니메이션이 정한 본의 자세 (쉬는 자세) |
| `Inert` | 모델이 옮겨진 거리 중 SpringBone 본 끝을 함께 옮기는 비율 (Dynamic Bone과 같은 이름) |
| `SwingAngle` | SpringBone 본 끝이 쉬는 방향에서 벗어난 각도 (도) |
| `SpringBoneCollider` | SpringBone이 부딪혀 밀려나는 몸 부위의 구나 캡슐. 물리 Collider와 다르다 |
| `FootPlacement` | 발을 발아래 땅 높이에 맞춰 다리를 굽히고 몸을 낮추는 일 (발 IK) |
| `Slope` | 가려는 방향으로 1m 갈 때 오르는 높이 (경사) |
| `Stride` | 한 걸음에 발이 앞뒤로 벌어지는 거리 (보폭) |
| `LegBend` | 허벅지·무릎·발목 세 본을 돌려 발목을 목표 위치에 닿게 하는 일 |
| `Attack` | 무기를 휘두르는 동작 하나 |
| `Combo` | 입력으로 이어지는 공격들의 순서 (1단~5단) |
| `ComboStep` | 콤보의 한 단 (0번째부터 센다) |
| `Cast` | 공격의 첫 단계 (시전) |
| `Hit` | 공격의 두 번째 단계 (판정). 한 틱이다 |
| `Recovery` | 공격의 마지막 단계 (마무리). 판정 다음 틱부터 공격이 끝날 때까지다. 이 안에서 다음 단 입력이 열린다 |
| `Buffered` | 일찍 누른 입력을 기억해 둔 상태 |
| `Aim` | 마우스가 가리키는 곳 |
| `Template` | 엔티티를 만들 때 넣는 컴포넌트 묶음 |
| `arrayIndex` | 컴포넌트 배열의 자리 |
| `entity` | 엔티티 번호 |

## 명령
```sh
# 에디터 상태와 컴파일 오류 확인 (코드를 고친 뒤)
unity status
unity recompile --project-path Project

# 정적 분석기 테스트와 빌드 (빌드가 DLL을 Project/Assets/Analyzers/로 복사한다)
dotnet test Tools/QuietGrove.Analyzers.Tests
dotnet build Tools/QuietGrove.Analyzers -c Release

# 리뷰 참조 도구 빌드 (리뷰 에이전트는 --no-build로 부른다)
dotnet build Tools/ReviewReferences

# Unity 테스트 (결과: Project/Temp/TestResults/<mode>.json)
sh Tools/Testing/run_tests.sh editmode [필터]
sh Tools/Testing/run_tests.sh playmode [필터]

# 컴포넌트 지도 (결과: Docs/ComponentMap/)
dotnet run --project Tools/ComponentMap
```

## 대화
- 응답은 항상 한국어로 한다.
- 질문에는 답만 한다. 파일 수정은 작업을 요청받았을 때만 한다.
- 확인 질문은 한 번에 하나씩 한다.
  - 이유: 여러 개를 묶어 물으면 답하는 쪽이 지치고, 짧은 답이 어느 질문에 대한 것인지 흐려진다.
- 규칙과 어긋나는 지시를 되묻거나 사용자가 정할 일을 확인할 때는 질문 도구(`AskUserQuestion`)의 선택 창으로 묻는다. 어긋나는 규칙과 이유, 부작용처럼 고르는 데 필요한 내용은 질문과 선택지 설명에 함께 적는다.
- 낯선 개념은 쉬운 비유와 "한 일"부터 설명하고, 구조와 용어는 나중에 붙인다.
- 새 시스템이나 규칙을 도입해야 하면 코드 작성 전에 묻는다.
- 설계에 값이 없는 작은 수치나 동작은 정해서 진행하되, 응답에 무엇을 정했는지 알린다.
- 지시가 `.claude/rules/`나 이 문서의 규칙과 어긋나면, 작업을 시작하기 전에 어긋나는 규칙과 그 규칙의 이유를 말하고 되묻는다. 사용자가 그래도 진행하라고 하면 지시를 따르고, 규칙을 고칠지 이번만 예외로 둘지 함께 확인한다.
  - 이유: 규칙을 조용히 어기면 문서와 코드가 어긋나고, 지시를 조용히 무시하면 사용자의 결정이 사라진다.
- 알고 있는 부작용(기능이 줄거나 동작이 바뀌는 것)이 있으면 작업을 시작하기 전에 말한다.
  - 이유: 작업 후에 알리면 되돌리는 작업이 생긴다.
- 이전 결정을 문제로 꼽기 전에, 그 결정의 이유가 아직 유효한지 먼저 확인한다.
  - 이유: 이유 있는 결정을 실수처럼 말하면 고칠 필요 없는 것을 고치게 된다.
- 커밋과 푸시는 사용자가 요청할 때만 한다. 사용자가 부른 스킬(`/review-to-issues`)의 절차에 든 커밋·푸시도 요청에 든다. 어느 경우든 실행 직전에 `.claude/settings.json`의 허락 창이 뜨고, 사용자가 거기서 허락한다.

## 설계
- 설계는 사용자가 요청에 붙여 준다. `feat` 작업인데 설계가 없거나, 붙여 준 설계에 필요한 내용이 없으면 묻는다. 기획 없이 게임 코드를 쓰지 않는다.
- 기능마다 먼저 **데이터가 하는 일 목록**(어떤 컴포넌트가 무슨 일을 하는지)을 사용자에게 확인받고, 그다음 테스트 → 구현 → diff 리뷰로 간다.
  - 이유: 컴포넌트를 게임 개념으로 묶으면 코드를 쓴 뒤에는 되돌리기 어렵다. 목록 단계에서 나누는 것이 가장 싸다.
- 이름은 Claude가 짓고 검사한다. 사용자에게는 단어표에 없는 개념의 단어만 묻고, 목록에서는 무엇을 나누고 무엇을 하는지를 확인받는다.
  - 이유: 이름을 모두 사용자가 확인하면 검사를 사용자에게 떠넘기는 것이 된다. 단어가 정해져 있으면 그 단어로 지은 이름은 다시 묻지 않아도 된다.
- 새로 만드는 타입과 public 메서드의 이름은 **이름 시험**을 거친다. 구현을 마친 뒤 diff 리뷰 전에, 그 기능의 이름을 모아서 한 번에 한다.
  - 이유: 시험 한 번에 에이전트 토큰이 6만 넘게 든다. 이름은 Claude가 바꾸므로 구현 뒤에 고쳐도 부담이 작다.
  - 새 에이전트(대화를 이어받지 않는 것)에게 이름과 한국어 뜻, 접미사의 뜻만 주고, 그것만으로 안에 든 값이나 하는 일을 짐작해 답하게 한다. 메서드는 인자의 타입과 이름도 함께 준다.
    - 이유: 인자에 드러난 말은 이름에서 되풀이하지 않으므로, 인자를 빼면 좋은 이름도 빗나간다. 예: `Register(World world)`.
  - 짐작이 실제와 다르면 이름을 고쳐 다시 시험한다. 짐작이 맞으면 더 다듬지 않는다. 두 번 고쳐도 다르면 사용자에게 묻는다.
  - 이유: 이름을 지은 쪽은 안에 든 것을 이미 알아서, 이름만으로 뜻이 통하는지 공정하게 볼 수 없다.

## 요청 범위
- 요청한 기능의 핵심 로직만 만든다. 연출(흔들림 등), HUD, 디버그 표시(OnGUI), 에디터 기즈모처럼 딸려 오는 것은 스스로 판단해 덧붙이지 않는다. 필요해 보이면 코드를 쓰기 전에 하나씩 묻는다.
  - 이유: 요청하지 않은 결정이 섞이면 검토할 양이 늘고, 원하지 않은 부분을 골라내 되돌리기 어렵다.
- 확인 질문의 답이 짧거나 모호하면, 범위를 넓히는 쪽으로 해석하지 않고 다시 묻는다.
  - 이유: "네" 한 마디를 모든 항목에 대한 허락으로 보면 사용자가 의도하지 않은 범위까지 구현하게 된다.

## 작업 범위
Claude는 코드, 도구, 기록, 문서를 쓰고, ArtCraft로 영상과 이미지를, Blender로 3D 모델을 다룬다. 만들고 수정하는 파일은 다음뿐이다.

- Unity 프로젝트 안: 스크립트 루트 아래의 `.cs`, `.asmdef`, `.asmref`와, 정적 분석기를 빌드해 `Project/Assets/Analyzers/`에 복사하는 `QuietGrove.Analyzers.dll` (`.meta`는 사용자가 다룬다)
- 정적 분석기: 소스 `Tools/QuietGrove.Analyzers/`와 테스트 `Tools/QuietGrove.Analyzers.Tests/`
  - 이유: 분석기는 Unity가 아닌 .NET 라이브러리로 빌드해야 해서, 소스를 `Assets` 안에 두면 Unity가 게임 코드로 컴파일하려 한다.
- 리뷰와 테스트 도구: `Tools/CodeReview/`, `Tools/ReviewReferences/`, `Tools/ReviewIssues/`, `Tools/Testing/`, 이슈 폼 `.github/ISSUE_TEMPLATE/`, 프로젝트 스킬 `.claude/skills/`
  - 도구를 고치기 전에 그 도구 폴더의 `README.md`를 읽는다. 함께 바꿔야 하는 파일이 거기 있다.
- 공용 설정: `.claude/settings.json`. 예외 없이 지킬 규칙은 문서가 아니라 여기의 권한 규칙으로 막는다. 지금은 `.meta`·씬·프리팹·에셋 편집을 막고(`deny`), 커밋과 푸시는 매번 사용자에게 묻는다(`ask`).
  - 이유: CLAUDE.md는 안내라서 Claude가 놓칠 수 있다. 권한 규칙은 Claude의 판단과 상관없이 적용된다.
- 컴포넌트 지도 도구: `Tools/ComponentMap/`. 컴포넌트의 필드마다 누가 넣고, 누가 읽고, 게임 중에 바뀌는지를 판정해 표로 낸다. 결과 표는 `Docs/ComponentMap/`에 둔다.
  - 이유: 분석기와 같이 .NET 프로그램으로 빌드해야 해서 `Assets` 밖에 둔다.
- 기록: 리뷰 결과, 도구 측정처럼 이슈와 커밋이 근거로 가리키는 기록은 `Docs/` 아래에 둔다.
  - 이유: 이슈, 커밋, 테스트가 무엇을 근거로 했는지 저장소에서 따라갈 수 있어야 한다. 대화나 임시 폴더에만 있으면 사라진다.
- 문서: 저장소의 `.md` 문서(루트 `README.md`, 이 문서 `CLAUDE.md`, 규칙 `.claude/rules/`)는 사용자와 함께 쓰고, 요청받은 부분만 고친다. 문장에는 저장소에서 확인한 사실만 쓴다.
  - 이유: README는 사용자가 밖에 내보이는 문서이고, `CLAUDE.md`와 규칙은 Claude가 따르는 기준이다. 확인하지 않은 내용이 섞이면 사용자가 설명하지 못하는 주장이 되고, 요청 없이 고치면 사용자가 정한 기준이 바뀐다.
- 다이어그램: `Docs/Image/`에 좌표로 직접 쓴 `.svg`. 상자와 선의 위치를 SVG 안에서 고친다.
  - 이유: 자동 배치 도구(Mermaid, PlantUML)는 상자 위치와 선이 닿는 곳을 정할 수 없다.
- 영상과 이미지: ArtCraft(영상 편집 FilmCraft, 이미지 편집 PhotoCraft)의 MCP 도구로 다룬다. 작업물은 저장소 밖에 두고, 저장 위치는 처음 작업할 때 묻는다. 게임에 넣을 이미지는 Claude가 파일로 만들어 두고, 에셋으로 넣는 일은 사용자가 에디터에서 한다.
  - 이유: 영상과 이미지 파일은 크고 자주 바뀌어서 저장소에 올리지 않는다. 에셋으로 넣으면 `.meta`가 생기므로 에디터에서 다룬다.
- 3D 모델: 무기 같은 모델을 Blender로 만든다. 작업물(`.blend`, `.fbx`)은 저장소 밖에 두고, 에셋으로 넣는 일과 프리팹에 붙이는 일은 사용자가 에디터에서 한다.

씬은 사용자에게 물어 허락받은 변경만 Claude가 열린 에디터에서 한다(`에디터와 파일`). 나머지(프리팹, 에셋, Unity 프로젝트 설정, `.meta`)는 사용자가 에디터에서 다룬다.

## 에디터와 파일
- 씬을 고쳐야 하면 어느 씬에 무엇을 바꾸는지 적어 고쳐도 되는지 묻고, 허락받으면 열린 에디터에서 `unity command`로 고친다. 사용자가 그 변경을 직접 요청했으면 다시 묻지 않는다. 씬 저장은 사용자가 한다.
  - 이유: 무엇을 놓을지는 Claude가 이미 알고 있어서, 사용자가 설명을 읽고 손으로 놓으면 오래 걸린다. 묻지 않고 고치면 사용자가 하던 작업과 섞인다.
- 그 밖에는 Claude가 에디터를 직접 조작하지 않는다. 에디터에서 할 일(프리팹, 에셋, Unity 프로젝트 설정)이 생기면 응답에 구체적으로 적는다.
- 코드를 고친 뒤에는 실행 중인 에디터의 컴파일 오류를 확인하고(`명령`의 recompile), 오류가 있으면 고친다. 연결된 에디터가 없으면 확인하지 못했다고 알리고, 에디터를 띄우거나 Play 모드에 들어가지 않는다.
  - 이유: 컴파일 오류를 Claude가 먼저 잡으면 사용자가 확인하는 일이 동작 검토로 줄어든다. 에디터 상태(열기, Play 모드)는 사용자의 작업을 끊을 수 있어 사용자가 정한다.
- recompile 결과 표가 비어도 분석기 경고가 빠질 수 있으니 `Editor.log`에서 `warning QG`를 함께 확인한다.
- **파일을 옮기거나 이름을 바꿀 때는 짝인 `.meta`와 함께 `git mv`로 옮긴다.** 아직 git이 추적하지 않는 파일은 `mv`로 옮긴다. 새 폴더의 `.meta`는 만들지 않고 Unity가 만들게 둔다.
  - 이유: GUID는 `.meta`에 있어서, `.cs`만 옮기거나 `.meta`를 새로 만들면 GUID가 끊어져 에셋과 씬의 참조가 사라진다. 짝을 함께 옮기면 GUID가 그대로 따라간다.
- 클래스 이름을 바꿀 때는 파일 이름과 코드를 이어서 바꾼 뒤 recompile한다.
  - 이유: 파일 이름과 클래스 이름이 다른 동안 Unity가 컴파일하면 MonoBehaviour와 ScriptableObject의 연결이 빠져 보인다.

## 정적 분석기
- 분석기를 고치면 테스트로 확인하고, Release로 빌드해 DLL을 Unity에 복사한다(`명령`). 규칙을 더하거나 바꾸면 먼저 그 규칙의 예시 문서(`Tools/QuietGrove.Analyzers.Tests/Examples/`)를 고치고, 분석기를 예시에 맞춘다.
  - 이유: 사용자는 분석기 코드(Roslyn)가 아니라 예시 문서로 규칙의 동작을 확인한다. 예시가 곧 테스트라 문서와 분석기가 어긋나지 않는다.
- DLL을 빌드한 직후에는 Unity의 domain reload와 겹치지 않게, 에디터가 ready가 된 뒤 recompile한다.

## 테스트
- Unity 테스트는 `run_tests.sh`로 돌린다(`명령`). 자세한 동작은 `Tools/Testing/README.md`에 있다.
- editmode는 사용자가 연 에디터에서 돌린다. 연결된 에디터가 없으면 돌리지 않는다.
- playmode는 테스트 전용 워크 트리 `../QuietGrove-Test`에서 배치 모드 에디터로 돌린다. 사용자가 연 에디터는 건드리지 않는다. 오래 걸리므로 백그라운드로 돌린다.
  - 이유: 다른 폴더의 배치 모드 에디터는 사용자의 에디터와 씬을 끊지 않는다. 같은 프로젝트 폴더는 에디터 둘이 동시에 열 수 없다.
- 한 틱 차이로 생기는 버그는 사람이 에디터에서 재현하기 어려우므로, 주로 테스트로 확인한다.

## 코드 리뷰
리뷰는 스킬 `/review-to-issues`로 한다. 리뷰 → 판정(테스트) → 판정 커밋 → 이슈 등록의 절차는 스킬(`.claude/skills/review-to-issues/SKILL.md`)에, 리뷰 도구와 흐름의 이유는 `Tools/CodeReview/README.md`에 있다. 여기에는 리뷰 밖에서도 지킬 것만 둔다.

- 기능(feat)을 마친 뒤의 리뷰는 그 기능의 diff를 대상으로 한다(diff 리뷰). 폴더 전체 리뷰는 폴더 전체가 대상일 때만 쓴다.
  - 이유: 전체 리뷰는 한 번에 에이전트 토큰이 100만 가까이 든다.
- 리뷰 원본(`Docs/Reviews/날짜-주제.json`)은 리뷰 도구가 낸 그대로 두고 고치지 않는다.
- 열린 리뷰 이슈는 테스트로 재현된 `reproduced`뿐이다. 고치지 않은 `reproduced` 테스트는 저장소에서 계속 실패한다. 열린 `reproduced` 이슈 수만큼 실패가 있는 것이 정상이니, 그 테스트를 지우거나 건너뛰게 하지 않는다.
- 고친 커밋의 메시지에 `Fixes #번호`를 적고, 실패하던 테스트가 통과로 바뀌는지 확인한다.
- `not-checked`로 닫은 이슈(`rule`, `cleanup`)를 나중에 고치면 판정 라벨을 `fixed-without-test`로 바꾸고 completed로 닫는다.
- 리뷰 기록이 든 브랜치는 squash나 rebase가 아니라 merge commit으로 합친다. 저장소 설정에서도 squash와 rebase 머지를 막는다.
  - 이유: squash나 rebase로 합치면 지우기 전의 `not-reproduced` 테스트가 든 판정 커밋이 main 기록에서 빠지거나 해시가 바뀌어, 이슈의 링크가 가리키는 커밋을 다시 돌릴 수 없다.
