---
name: review-to-issues
description: QuietGrove 코드를 리뷰하고, 지적마다 테스트나 사용자 판단으로 판정을 정한 뒤, 리뷰 원본과 테스트를 커밋·푸시하고 모든 지적을 판정과 함께 GitHub 이슈로 등록한다. 재현된 버그만 열어 둔다. 기능(feat)을 마친 뒤 그 기능의 diff를 리뷰할 때 쓴다(폴더 전체 리뷰도 고를 수 있다). 고치기는 하지 않는다.
---

# 리뷰 → 판정(테스트, 질문) → 판정 커밋 → 이슈 등록

코드 리뷰의 지적은 추측이다. 이 스킬은 지적마다 판정을 정해 **모든 지적을 이슈로 남기고**, 고치기 전 코드에서 실패하는 테스트가 있는 지적(`reproduced`)만 열어 둔다. 나머지는 판정과 함께 닫아 기록으로 남긴다. 이슈 등록에서 끝난다. 커밋은 판정 커밋(원본과 테스트)과 지우기 커밋(재현되지 않은 테스트)만 하고 바로 푸시한다. 고치기는 하지 않는다.

도구:
- 리뷰: `Tools/CodeReview/diff-review.workflow.js`(diff 리뷰, 기본) 또는 `Tools/CodeReview/review.workflow.js`(전체 리뷰) (워크플로)
- 참조 찾기: `Tools/ReviewReferences/` (리뷰 에이전트가 `dotnet run --no-build`로 부른다)
- 테스트 실행: `sh Tools/Testing/run_tests.sh editmode|playmode [필터]` → 결과 `Project/Temp/TestResults/<mode>.json`
- 이슈 등록: `python Tools/ReviewIssues/review_issue.py ... --results <결과 파일> --create`

이 스킬을 부른 것 자체가 워크플로 실행에 대한 동의다.

## 1. 리뷰 범위를 정하고 보여 준다

어느 도구로 리뷰할지 정한다. 기능(feat)을 마친 뒤의 리뷰는 diff 리뷰다. 사용자가 전체 리뷰(폴더 전체)를 말했을 때만 전체 리뷰를 쓴다.

**diff 리뷰** (`diff-review.workflow.js`): 기능이 바꾼 코드만 본다. `base`는 기능 브랜치가 갈라진 커밋(`git merge-base main HEAD`)이다. 사용자가 다른 범위를 말하면 그것을 쓴다.

```json
{
  "date": "YYYY-MM-DD (오늘)",
  "base": "git merge-base main HEAD의 짧은 해시",
  "commit": "git rev-parse --short HEAD의 값",
  "context": "이번 리뷰의 상황 (어떤 기능을 마쳤는지 등). 없으면 빈 문자열",
  "areas": [
    { "key": "A1", "name": "A1. 영역 이름", "files": ["Project/Assets/Scripts/... (base..commit에서 바뀐 .cs 파일)"], "focus": "특히 볼 것" }
  ]
}
```

- 바뀐 파일은 `git diff --name-only --diff-filter=AMR <base> <commit> -- Project/Assets/Scripts`로 구하고(지운 파일은 읽을 수 없어 뺀다), 크기는 `git diff --stat`으로 본다. 테스트(`Tests/`)와 에디터 도구(`Editor/`)는 넣지 않는다. 생성 코드(`Core/InputActions.cs`)도 넣지 않는다.
- 바뀐 파일을 개념 폴더(Systems의 하위 폴더, Utilities, Core, Presentation, UserInterface 등)로 묶어 영역을 만든다. 바뀐 줄이 1,000줄 안팎이 될 때마다 영역을 하나씩 나눈다. diff가 작으면 영역 하나로 둔다.
- 바뀐 파일이 없으면 리뷰하지 않고 알린다.

**전체 리뷰** (`review.workflow.js`): 폴더 전체를 본다. `areas`의 영역마다 `files` 대신 `scope`(폴더나 파일 경로)를 주고, `base`는 없다.

- 영역 하나는 끝까지 읽을 수 있는 양(대략 2,500~5,000줄)으로 나눈다. 에이전트 수는 영역 수와 같다.

두 도구 모두:
- 리뷰할 파일(스크립트 루트 아래)에 커밋하지 않은 변경이 있으면, 리뷰 결과의 줄 번호가 커밋과 어긋나므로 사용자에게 알리고 멈춘다. 문서처럼 리뷰하지 않는 파일의 변경은 상관없다.
- 실행 전에 다음을 보여 주고 확인받는다. 워크플로는 비용이 커서 이 확인은 생략하지 않는다.
  - 쓰는 도구와 범위. 예: `도구: diff 리뷰 (diff-review.workflow.js), base <짧은 해시> → commit <짧은 해시>`. diff 리뷰라면 "폴더 전체를 보려면 '전체 리뷰'라고 말해 달라"를 덧붙인다.
  - `args`
  - 리뷰 결과 파일 이름(`Docs/Reviews/날짜-주제.json`)
  - 이유: 도구를 따로 묻지 않고 기본(diff 리뷰)으로 정하는 대신, 실행 전에 어느 도구로 도는지 보이게 해서 비용을 쓰기 전에 바꿀 수 있게 한다.

## 2. 리뷰를 실행하고 원본을 저장한다

- 실행 전에 참조 도구를 빌드한다: `dotnet build Tools/ReviewReferences`. 에이전트는 빌드하지 않고(`--no-build`) 부르므로, 빌드가 실패하면 실행하지 않고 사용자에게 알린다.
  - 이유: 에이전트 여럿이 동시에 빌드하면 같은 `obj/`에 겹쳐 쓴다.
- `Workflow({ scriptPath: "Tools/CodeReview/diff-review.workflow.js", args })`(전체 리뷰는 `review.workflow.js`)로 실행한다. 백그라운드로 돌고, 끝나면 알림이 온다.
- 알림의 결과 파일(task output)을 그대로 `Docs/Reviews/날짜-주제.json`으로 복사한다. 원본은 고치지 않는다.
- 지적 번호는 원본의 `result.areas[].findings[]`를 순서대로 이어 센 번호(1부터)다.

## 3. 지적을 나눈다

판정은 다섯 가지다. 뜻은 이슈 폼(`.github/ISSUE_TEMPLATE/review-finding.yml`)의 판정 칸에 있다.

- 같은 뿌리의 지적은 묶는다. 대표 하나만 판정하고, 나머지는 그 이슈의 관련 지적(`--related`)으로 넣는다.
- `rule`, `cleanup`은 `not-checked`로 둔다. 테스트로 확인할 동작이 없다.
- `bug`, `inconsistency` 중 지적대로 동작해도 기획 의도일 수 있는 것(지적의 description이 의도일 수 있다고 적었거나, 수치·표시 방식의 선택인 것)은 테스트를 쓰기 전에 한 번에 묻는다. 의도라고 하면 `intended`로 두고 테스트하지 않는다. 사용자가 답한 내용을 판정 이유에 적는다.
- 나머지 `bug`, `inconsistency`는 4단계에서 테스트한다.

## 4. 지적마다 실패하는 테스트를 쓰고 돌린다

지적의 `failureScenario`를 재현하는 테스트를 쓴다. 규칙은 `.claude/rules/architecture.md`의 `Tests/EditMode/`, `Tests/PlayMode/` 항목을 따른다.

- **System 하나로 드러나면 EditMode** (`Project/Assets/Scripts/Tests/EditMode/`): 필요한 컴포넌트 배열(`ComponentArray<T>`)과 요청 큐만 만들어 `Tick`을 부른다. 클래스 이름은 `<System 이름>Tests`.
- **World의 호출 순서, 씬(지형, NavMesh)에 달리면 PlayMode** (`Project/Assets/Scripts/Tests/PlayMode/`): `WorldTestScene`으로 씬을 불러와 상황을 만들고 `world.Tick()`을 직접 부른다. World의 private 데이터는 `WorldTestScene`의 접근자로, 거기 없는 값은 `PrivateFieldAccess`로 읽고 쓴다. 게임 코드에 테스트용 통로를 더하지 않는다.
  - `WorldTestScene`과 `PrivateFieldAccess`는 테스트 도우미다. `Tests/PlayMode/`에 아직 없으면 처음 필요할 때 거기에 만들고, 판정 커밋에 함께 넣는다.
- **표시(ViewSystem, UI View, Presenter)에 달리면 PlayMode에서 대상 하나 단위로**: 필요한 참조만 붙인 View를 테스트가 만들고 ViewSystem의 `Render`나 UI의 표시 메서드를 부른다. private 직렬화 필드는 `PrivateFieldAccess`로 채운다. 클래스 이름은 `<대상 이름>Tests`.
- 확인 줄에는 무엇이 틀렸는지 알 수 있는 메시지를 단다. 이 메시지가 이슈의 증거로 들어간다.
- 정상 동작을 지키는 대조 테스트를 함께 쓰면, 테스트가 버그만 골라 잡는지 보인다.

테스트를 돌린다. EditMode는 여러 지적을 모아 한 번에, PlayMode는 몇 분 걸리므로 모아서 백그라운드로 돌린다.

```sh
sh Tools/Testing/run_tests.sh editmode
sh Tools/Testing/run_tests.sh playmode
```

결과를 판정한다.

| 결과 | 판정 | 할 일 |
|---|---|---|
| 지적을 재현하는 확인 줄에서 실패 | `reproduced` | 테스트를 남긴다. 판정 커밋에 들어가고, 고칠 때까지 실패한 채 남는다 |
| 통과 | `not-reproduced` | 테스트를 남긴다. 판정 커밋에 들어간 뒤, 다음 커밋에서 지운다 |
| 씬 로드, 준비 단계, 컴파일에서 실패 | 테스트가 틀림 | 테스트를 고쳐 다시 돌린다. 재현으로 보지 않는다 |

## 5. 판정 커밋과 지우기 커밋을 올린다

이슈의 출처와 확인한 테스트는 판정 커밋의 줄로 링크된다. 그래서 이슈를 등록하기 전에 두 커밋을 GitHub에 올린다. 스킬을 부른 것이 이 커밋·푸시의 요청이라 채팅으로 따로 묻지 않는다. 실행 직전에 뜨는 허락 창(`.claude/settings.json`의 `ask`)에서 사용자가 허락한다.

- 이유: `not-reproduced` 테스트는 그때의 게임 코드와 테스트 도우미에 기대서 돈 것이라, 나중에 "테스트가 틀렸던 것 아닌가"를 확인하려면 판정 커밋을 체크아웃해 그대로 다시 돌릴 수 있어야 한다. 본문에 붙인 코드만으로는 시간이 지나면 컴파일되지 않거나 다른 것을 테스트한다.

브랜치: 리뷰한 기능 브랜치에서 한다. main에 있으면 먼저 `review/<날짜-주제>` 브랜치를 만든다.

```sh
# 판정 커밋: 원본과 이번에 쓴 테스트 전부(테스트 도우미의 변경 포함)
git add Docs/Reviews/날짜-주제.json Project/Assets/Scripts/Tests/...
git commit -m "test: <리뷰 범위> 리뷰 원본과 지적을 확인한 테스트를 남김"
# 지우기 커밋: not-reproduced 테스트만(.meta까지)
git rm Project/Assets/Scripts/Tests/.../<NotReproduced>Tests.cs Project/Assets/Scripts/Tests/.../<NotReproduced>Tests.cs.meta
git commit -m "test: 재현되지 않은 지적의 테스트를 지움"
git push
```

- 판정 커밋의 해시를 기억해 둔다. 6단계에서 `--test-commit`으로 넘긴다.
- 한 테스트 파일에 reproduced 테스트와 not-reproduced 테스트가 함께 있으면, 지우기 커밋에서는 not-reproduced 메서드만 지운다.
- 재현된 지적이 없어도 원본은 커밋한다. `not-reproduced` 테스트가 없으면 지우기 커밋은 만들지 않는다.
- 지금 브랜치에 푸시하지 않은 다른 커밋이 있으면 함께 올라간다. 보고할 때 알린다.

## 6. 모든 지적을 판정과 함께 이슈로 등록한다

지적마다(묶은 지적은 대표만) 바로 등록한다. 본문을 따로 보여 주거나 확인받지 않는다. 도구가 `review-finding`과 판정 라벨을 붙이고, `reproduced`가 아니면 not planned로 닫는다.

```sh
# reproduced
python Tools/ReviewIssues/review_issue.py --review Docs/Reviews/날짜-주제.json --finding <번호> [--related <번호>] \
    --verdict reproduced --test-commit <판정 커밋> --test <테스트 이름> [--test ...] \
    --results Project/Temp/TestResults/editmode.json [--results Project/Temp/TestResults/playmode.json] --create
# not-reproduced (테스트 코드는 도구가 판정 커밋에서 읽어 본문에 접어 붙인다)
python Tools/ReviewIssues/review_issue.py --review ... --finding <번호> --verdict not-reproduced \
    --test-commit <판정 커밋> --test <테스트 이름> --results <결과 파일> --reason "<무엇을 만들어 봤는지>" --create
# intended, not-checked
python Tools/ReviewIssues/review_issue.py --review ... --finding <번호> --verdict intended --reason "<사용자가 답한 내용>" --create
```

- 테스트 이름은 결과 파일의 `fullName` 끝부분만 줘도 된다.
- 결과 파일에서 그 테스트의 상태가 판정과 맞지 않으면(reproduced인데 통과, not-reproduced인데 실패) 도구가 등록을 거부한다. 이때는 4단계 판정으로 돌아간다.
- 판정 커밋이 푸시되지 않았거나, 그 커밋에서 테스트 메서드를 하나로 찾지 못하면 도구가 등록을 거부한다. 이때는 5단계로 돌아간다.
- 같은 지적을 출처나 관련 지적으로 가진 이슈가 이미 있으면 도구가 등록을 거부한다.
- 원본이 커밋되지 않았거나, 고친 채이거나, 원본이 든 커밋이 푸시되지 않았으면 도구가 등록을 거부한다.

## 7. 보고한다

- 리뷰 원본 경로와 지적 수, 판정 커밋과 지우기 커밋(함께 푸시된 다른 커밋이 있으면 그것도)
- 판정별 이슈 수와, 열어 둔 이슈(`reproduced`)의 번호, 제목, 증거가 된 테스트
- `not-reproduced`로 닫은 이슈와 지운 테스트
- `reproduced` 테스트는 고칠 때까지 실패한 채 남는다. 고칠 때는 그 기능을 만든 브랜치에서 이슈마다 `Fixes #번호`로 커밋한다고 알린다(이미 main에 머지됐으면 main에서 만든 `fix/issue-<번호>` 브랜치에서).
