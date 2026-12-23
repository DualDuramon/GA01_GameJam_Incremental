# 플레이어 업그레이드 설계 결정 기록 (ADR)

- 기준 문서: [spec-fixed.md](spec-fixed.md). 규칙이 서로 다르게 읽히면 기획서가 우선한다.
- 작성일: 2026-12-23
- 범위: 마법 단계, 피해량 강화, 마법서의 구매와 효과, 강화 카드, 단계별 마법 모습, 테스트 기능. 이 문서는 설계만 다루며 구현은 포함하지 않는다.

**상태 표기**

- **승인**: 질의응답에서 사용자가 직접 골랐거나 검토 후 승인한 결정. 이 문서의 결정은 모두 승인이다
- **미확인**: 실제로 실행하거나 재생해 보지 않은 내용

**이 문서가 대체하는 이전 결정**

| 이전 문서 | 대체되는 내용 | 이 문서 |
| --- | --- | --- |
| [경험치 획득 ADR](../playerExpGain/adr.md) ADR-03 | `PlayerExperience`가 현재 경험치를 보유 | ADR-04, ADR-05 |
| 경험치 획득 ADR-04, ADR-06 | 구슬이 `PlayerExperience.Gain`을 호출, 배율도 여기서 보유 | ADR-05 |
| 경험치 획득 ADR-09 | `E` 키로 경험치 10 소비 | ADR-14 |
| 경험치 획득 ADR-10 | 줄여 쓰기를 `Experience.ToString()`이 담당 | ADR-12 |
| [노멀 공격 ADR](../playerNormalAttack/adr.md) ADR-03, ADR-04 | 피해와 HP가 `int` | ADR-09 |
| 노멀 공격 ADR-06 | 공격 수치를 `NormalAttackData` 에셋에 보관 | ADR-01, ADR-14 |
| 두 문서의 스크립트 목록 | "싱글턴은 쓰지 않는다" | ADR-05 (매니저 두 개만 예외) |

## 결정 요약

| 번호 | 주제 | 결정 | 상태 |
| --- | --- | --- | --- |
| ADR-01 | 강화 기획 데이터 | 순수 C# 클래스 `UpgradeSpec`. 임시 값은 이를 감싸는 ScriptableObject에 둔다 | 승인 |
| ADR-02 | 계층 구조 | UI, Manager, UseCase, Domain, Repository로 나눈다 | 승인 |
| ADR-03 | 구매 처리 | `UpgradeManager`가 요청을 받아 `PurchaseUpgradeUseCase`를 실행한다 | 승인 |
| ADR-04 | 레벨과 재화의 원본 | 도메인 객체 `UpgradeLevels`와 `Wallet`이 갖고 매니저가 보관한다 | 승인 |
| ADR-05 | 매니저 구성과 수명 | `CurrencyManager`와 `UpgradeManager`를 씬이 바뀌어도 유지되는 오브젝트 하나에 둔다 | 승인 |
| ADR-06 | 구매 결과의 반영 | `UpgradeManager`의 변경 이벤트를 `PlayerUpgrade`와 카드가 듣는다 | 승인 |
| ADR-07 | 공격 능력치 | `PlayerNormalAttack`이 `PlayerUpgrade`의 현재 값을 읽는다 | 승인 |
| ADR-08 | Repository와 초기화 | `IUpgradeRepository` 인터페이스와 동기 방식의 로컬 구현을 둔다 | 승인 |
| ADR-09 | 피해의 수 표현 | 피해와 HP를 `double`로 바꾸고, 올림은 오차를 흡수한다 | 승인 |
| ADR-10 | 단계별 마법 모습 | 프리팹 3개를 `PlayerNormalAttack` 인스펙터에 단계별로 연결한다 | 승인 |
| ADR-11 | 강화 카드 | `UI_UpgradeCard` 하나에 강화 종류를 지정한다 | 승인 |
| ADR-12 | 큰 수 표기 | 도메인의 `NumberFormatter`로 옮기고 내림과 올림을 고른다 | 승인 |
| ADR-13 | 카드 설명의 배치 | 두 줄까지 쓰고 글자 크기를 통일한다 | 승인 |
| ADR-14 | 기존 코드 정리와 테스트 기능 | `PlayerExperience`, `NormalAttackData`, `TestExperienceSpender`를 없애고 `E` 키 지급을 만든다 | 승인 |

**처음 주제 목록에서 바뀐 점**

- "레벨 보유와 구매 처리"는 사용자가 UI/UseCase/Manager/Domain/Repository 계층을 요청해 ADR-02~05로 나눴다.
- "초기화 순서"는 Repository와 함께 ADR-08에 적었다.
- 질문 13개로 ADR-01~13의 핵심을 정했다. ADR-14와 각 결정의 세부(어셈블리 배치, 프리팹 구성, 카드 배치 수치 등)는 추천안으로 정리해 보고했고, 사용자가 바꿀 내용 없이 다음 작업을 지시해 승인했다(2026-12-23).

---

## ADR-01. 강화 기획 데이터의 형태

**상태:** 승인

**배경**

- 원문 요구: 강화 기획 데이터는 나중에 서버에서 받을 예정이므로 클래스로 만든다.
- 기획서 2장의 값은 모두 코드를 고치지 않고 조절할 수 있어야 한다.
- `Domain` 어셈블리는 엔진 참조가 꺼져 있다(`noEngineReferences: true`). 그래서 `[SerializeField]`를 쓸 수 없다.

**결정**

- `UpgradeSpec`을 `Domain`에 순수 C# 클래스로 둔다. `[Serializable]`을 붙이고 필드는 public으로 연다.
- 담는 값은 다음과 같다.
  - 마법 단계 목록: 이름, 기본 피해, 반경, 재발사 시간, 낙하 시간, 구매 비용. 마법의 최대 단계는 목록의 길이다.
  - 피해량 강화와 마법서: 첫 비용, 비용 증가율, 효과 증가율
- 비용 필드는 `double`로 두고, `TryGetNextCost`가 `Experience`로 바꿔 돌려준다. `Experience`는 읽기 전용 구조체라 Unity가 저장하지 못한다.
- 비용과 효과 계산도 `UpgradeSpec`이 맡는다. 실행 중에는 값을 바꾸지 않는다.

| 멤버 | 역할 |
| --- | --- |
| `bool IsMaxLevel(UpgradeType type, int level)` | 최대치인지 확인 |
| `bool TryGetNextCost(UpgradeType type, int level, out Experience cost)` | 다음 비용. 최대치이면 false |
| `MagicStageSpec GetMagicStage(int stage)` | 그 단계의 스펙 |
| `double GetDamage(int stage, int damageLevel)` | 강화까지 적용한 실제 피해 |
| `double GetExperienceMultiplier(int spellBookLevel)` | 경험치 획득 배율 |

- 임시 값은 `UpgradeSpecData`(ScriptableObject, `Datas/`)가 `UpgradeSpec` 하나를 필드로 갖고, 에셋은 `Assets/06_Datas/UpgradeSpecData.asset`에 둔다.
- 궁수와 전사의 수치는 이번 코드에 넣지 않는다. 쓰는 곳이 없기 때문이다. 기획서 2장의 표가 기준이고, 동료 기능에서 추가한다.

**검토한 대안**

- **ScriptableObject에 직접 필드를 둠:** 가장 단순하고 기존 데이터와 같은 방식이다. 하지만 서버 응답을 바로 담기 어려워 나중에 구조를 바꿔야 하고, 원문의 클래스 요구와 맞지 않는다.
- **순수 클래스와 JSON 파일:** 서버에서 받는 과정과 가장 비슷하다. 하지만 인스펙터에서 조정할 수 없고, 서버 형식이 없어 추측해야 한다.

**결과**

- 좋아지는 점: 서버가 생기면 같은 클래스에 응답을 채우면 된다. 비용과 효과를 단위 테스트할 수 있다.
- 감수할 점: public 필드라 값을 바꾸는 코드를 컴파일러가 막지 못한다. 에셋의 값을 실행 중에 바꾸면 에디터에서 원본이 바뀐다.
- **확인됨(구현 2단계):** 엔진 참조가 꺼진 어셈블리의 `[Serializable]` 클래스도 직렬화된다. 에셋의 값을 바꿔 저장하고 다시 임포트해도 바꾼 값이 남았다.
- 다시 검토할 조건: 서버의 데이터 형식이 정해질 때.

---

## ADR-02. 계층 구조

**상태:** 승인

**배경**

- 사용자 요구: 재화는 아웃게임 요소이므로 UI/UseCase/Manager/Domain/Repository 계층을 둔다.
- 구매 흐름은 "구매 버튼 → 매니저 → 재화 처리 → 플레이어의 Upgrade 컴포넌트 반영"이고, 처리는 UseCase가 맡는다.

**결정**

| 계층 | 하는 일 | 스크립트 |
| --- | --- | --- |
| UI | 표시와 입력. 규칙을 판단하지 않는다 | `UI_UpgradeCard`, `UI_ExperienceView` |
| Manager | 씬과 도메인을 잇는 진입점. 도메인 객체를 보관한다 | `UpgradeManager`, `CurrencyManager` |
| UseCase | 여러 도메인 객체를 묶어 한 가지 작업을 처리한다 | `PurchaseUpgradeUseCase` |
| Domain | 값과 규칙 | `Experience`, `Wallet`, `UpgradeLevels`, `UpgradeSpec`, `NumberFormatter`, `Rounding`, `IUpgradeRepository` |
| Repository | 데이터를 읽고 쓴다 | `LocalUpgradeRepository` |
| Player | 결과를 전투에 반영한다 | `PlayerUpgrade`, `PlayerNormalAttack` |

- Repository의 인터페이스는 `Domain`에, 구현은 `Repository/`에 둔다. UseCase가 저장 방식을 모르게 하기 위해서다.
- `UseCase/`에 엔진 참조가 없는 `UseCase` asmdef를 새로 두고 `Domain`만 참조하게 한다. 기존 `Domain.Tests` asmdef에 `UseCase` 참조를 추가한다.
- 나머지 폴더(`Manager/`, `Repository/`, `Player/`, `UI/`)는 지금처럼 Assembly-CSharp에 둔다.

**검토한 대안**

- **UseCase 없이 매니저가 구매를 처리:** 파일이 적고 한 곳에서 읽힌다. 하지만 구매 과정을 단위 테스트할 수 없고, 사용자가 UseCase를 요청했다.
- **UseCase를 폴더로만 분리:** asmdef가 늘지 않는다. 하지만 테스트 어셈블리는 Assembly-CSharp를 참조할 수 없어 구매 과정을 테스트할 수 없다.
- **모든 계층에 asmdef:** 의존 방향을 컴파일러가 모두 막아 준다. 하지만 기존 스크립트 전체를 옮겨야 해 이번 범위에 비해 크다.

**결과**

- 좋아지는 점: 구매 규칙 전체를 플레이 없이 확인할 수 있다. 동료 해금은 UseCase를 추가해 같은 흐름을 탄다.
- 감수할 점: 구매 하나를 따라가려면 파일 네 개(카드, 매니저, UseCase, 도메인)를 거친다.

---

## ADR-03. 구매 처리

**상태:** 승인

**배경**

- 충분하면 비용만큼 차감하고 레벨을 올린다. 부족하면 아무것도 바뀌지 않는다(기획서 3장).
- 클릭마다 그 시점의 비용으로 따로 판단한다.

**결정**

1. 카드가 `UpgradeManager.TryPurchase(UpgradeType type)`을 부른다.
2. 매니저가 `PurchaseUpgradeUseCase.Execute(type)`을 실행한다. UseCase의 순서는 다음과 같다.
   1. `UpgradeSpec`에서 다음 비용을 얻는다. 최대치이면 실패로 끝낸다.
   2. `Wallet.TrySpend`로 차감한다. 부족하면 실패로 끝낸다.
   3. `UpgradeLevels`의 레벨을 1 올린다.
   4. `IUpgradeRepository.SaveLevels`를 부른다.
3. 성공하면 매니저가 획득 배율을 `CurrencyManager`에 넣고 변경 이벤트를 낸다(ADR-06).
4. 매니저는 성공 여부를 카드에 돌려준다.

- `UpgradeType`은 `MagicStage`, `Damage`, `SpellBook` 세 가지다. 구매할 수 없는 동료는 넣지 않는다.

**검토한 대안**

- **`UpgradeManager` 컴포넌트가 모두 처리:** 처음 추천안이다. 사용자가 처리 로직을 UseCase로 분리하도록 정했다.
- **카드가 UseCase를 직접 실행:** 매니저를 거치지 않아 짧다. 하지만 구매 뒤의 배율 적용과 알림을 카드가 알아야 한다.

**결과**

- 좋아지는 점: 레벨이 오르는 경로가 하나뿐이다.
- 감수할 점: 차감이 레벨 상승보다 먼저라, 지갑의 알림을 받은 카드가 옛 레벨로 한 번 갱신된 뒤 다시 갱신된다. 같은 프레임 안이라 화면에는 보이지 않는다.
- 다시 검토할 조건: 서버가 구매를 판정하게 될 때. 차감과 레벨 상승을 서버의 응답 뒤로 옮겨야 한다.

---

## ADR-04. 레벨과 재화의 원본

**상태:** 승인

**배경**

- 재화와 해금은 플레이어가 없는 아웃게임에서도 다뤄야 한다.
- 경험치 획득 ADR-03은 "MonoBehaviour 없이 보유량을 다뤄야 할 때" 지갑 클래스를 다시 검토하기로 했다. 지금이 그 경우다.

**결정**

- `Wallet`(Domain, 일반 클래스)이 현재 경험치를 갖는다. 나중에 Jam을 추가한다.

| 멤버 | 역할 |
| --- | --- |
| `Experience Experience` | 현재 보유량. 0에서 시작한다 |
| `void Gain(Experience amount)` | 더한다. 배율은 모른다 |
| `bool TrySpend(Experience cost)` | `Experience`에 판단을 맡기고, 성공했을 때만 차감한다 |
| `event Action<Experience> ExperienceChanged` | 지급과 소비 성공 때 알린다 |

- `UpgradeLevels`(Domain, 일반 클래스)가 강화 세 가지의 레벨을 갖는다. 모두 1에서 시작한다. 레벨을 올리는 메서드는 UseCase만 부른다.
- `PlayerUpgrade`는 레벨의 원본을 갖지 않고, 전투용 능력치만 갖는다(ADR-07).

**검토한 대안**

- **레벨을 `PlayerUpgrade`가 보유:** 플레이어의 상태가 플레이어에 있어 직관적이다. 하지만 아웃게임에서 읽을 수 없고, 씬이 바뀌면 사라진다.
- **경험치를 지금의 `PlayerExperience`에 유지:** 기존 코드를 가장 적게 고친다. 하지만 재화가 인게임 플레이어에 묶이고 UseCase를 단위 테스트하기 어렵다.

**결과**

- 좋아지는 점: 재화와 레벨이 씬과 플레이어에서 독립한다.
- 감수할 점: `Wallet`과 `UpgradeLevels`를 바꾸는 메서드가 public이라, UseCase를 거치지 않는 호출을 컴파일러가 막지 못한다.

---

## ADR-05. 매니저 구성과 수명

**상태:** 승인

**배경**

- 인게임과 아웃게임이 다른 씬이 되어도 레벨과 재화가 유지되어야 한다. 지금 빌드에 들어가는 씬은 `GameScene` 하나다.
- 경험치를 주는 곳은 앞으로 광석, 보스, 오프라인 수입으로 늘어나며 강화와 관계가 없다.

**결정**

- 최상위 오브젝트 `Managers`에 `CurrencyManager`와 `UpgradeManager`를 함께 붙인다. `DontDestroyOnLoad`로 유지하고, 각각 `Instance`로 접근한다.
- 이미 `Instance`가 있으면 나중에 만들어진 쪽이 자신의 오브젝트를 파괴하고 초기화하지 않는다. 씬을 다시 불러와도 처음 것이 남는다.
- 싱글턴은 이 둘뿐이다. 씬 안의 스크립트끼리는 지금처럼 인스펙터로 연결한다.
- `CurrencyManager`
  - `Wallet`을 보관하고 읽을 수 있게 연다.
  - 획득 배율을 갖고, `GainExperience(Experience baseAmount)`에서 곱해 지갑에 더한다. 소비에는 곱하지 않는다.
  - 강화를 모른다. 배율은 `UpgradeManager`가 초기화할 때와 구매에 성공했을 때 넣어 준다.
- `UpgradeManager`
  - `UpgradeSpec`과 `UpgradeLevels`를 보관하고, 구매 요청을 받고, 변경을 알린다.
  - `CurrencyManager`는 같은 오브젝트에 있으므로 인스펙터로 연결한다.

**검토한 대안**

- **`UpgradeManager` 하나가 재화까지 담당:** 싱글턴이 하나로 가장 단순하다. 하지만 구슬이 경험치를 주려고 강화 매니저를 부르게 된다.
- **`GameManager` 하나가 두 매니저를 보관:** 싱글턴이 하나지만 접근이 한 단계 길어지고, 다른 기능이 계속 붙기 쉽다.
- **`GameScene` 안에만 두고 인스펙터로 연결:** 싱글턴이 없어 가장 단순하다. 하지만 아웃게임이 별도 씬이 되면 상태가 유지되지 않는다.

**결과**

- 좋아지는 점: 구슬과 경험치 표시는 재화만 안다. 아웃게임은 같은 매니저를 그대로 쓴다.
- 감수할 점: `Instance`를 쓰는 스크립트는 인스펙터만 보고 의존을 알 수 없다. 스크립트 목록에 적어 보완한다.
- 다시 검토할 조건: 유지해야 하는 매니저가 계속 늘어날 때.

---

## ADR-06. 구매 결과의 반영

**상태:** 승인

**배경**

- 구매하면 전투 능력치와 카드 여러 장이 함께 바뀐다. 피해량을 강화하면 마법 단계 카드의 피해도 바뀐다(기획서 5장).
- CLAUDE.md: 이벤트는 듣는 쪽이 여럿일 때 쓰고, 받아서 다시 내보내는 중계 계층은 만들지 않는다.

**결정**

- `UpgradeManager`가 `event Action Changed`를 구매 성공 뒤에 한 번 낸다. `PlayerUpgrade`와 카드가 듣는다.
- 듣는 쪽은 켜질 때(`OnEnable`) 현재 값을 한 번 읽고, 그 뒤로 이벤트를 듣는다.
- 경험치 변경은 `Wallet.ExperienceChanged`가 직접 알린다. UI가 `CurrencyManager.Instance.Wallet`에 바로 구독한다. `CurrencyManager`는 다시 내보내지 않는다.
- 듣는 쪽은 구독할 때 얻은 매니저나 지갑의 참조를 보관했다가, 꺼질 때 그 참조에서 구독을 해제한다. `Instance`를 다시 읽으면 종료 중이나 씬을 다시 불러올 때 다른 대상이거나 이미 파괴된 대상일 수 있다.
- 카드의 구매 성공 연출은 이벤트가 아니라 `TryPurchase`의 반환값으로 재생한다. 누른 카드만 튀어야 하기 때문이다.

**검토한 대안**

- **매니저가 `PlayerUpgrade`를 직접 호출:** 흐름이 코드에 그대로 보인다. 하지만 유지되는 매니저에 씬마다 새로 생기는 플레이어를 등록하고 해제해야 한다.
- **매 프레임 읽기:** 이벤트가 없어 가장 단순하다. 하지만 카드 글자를 매 프레임 만들어 메모리 할당이 계속 생긴다.

**결과**

- 좋아지는 점: 매니저가 플레이어와 UI를 모른다. 플레이어가 없는 씬에서도 동작한다.
- 감수할 점: 누가 반응하는지 보려면 구독을 검색해야 한다.

---

## ADR-07. 공격 능력치

**상태:** 승인

**배경**

- 떨어지던 마법은 발사할 때의 값을 유지하고, 다음 발사부터 새 값을 쓴다. 진행 중인 대기는 원래 시간대로 끝난다. 조준 원은 바로 새 범위로 바뀐다(기획서 4장).
- 지금 `PlayerNormalAttack`은 `NormalAttackData`를 읽고, 조준 원의 진행도를 `남은 시간 ÷ 재발사 시간`으로 계산한다.

**결정**

- `PlayerUpgrade`(MonoBehaviour)를 `PlayerNormalAttack`과 같은 오브젝트에 붙인다. 마법 단계, 실제 피해, 반경, 재발사 시간, 낙하 시간을 읽을 수 있게 열고, 변경 이벤트를 받으면 `UpgradeSpec`으로 다시 계산한다.
- `PlayerNormalAttack`은 `NormalAttackData` 대신 `PlayerUpgrade`를 읽는다. 조준 원은 매 프레임, 나머지는 발사할 때 읽는다.
- 떨어지는 마법은 지금처럼 `MeteorLaunchData`로 받은 값을 착탄까지 쓴다. 바뀌는 것이 없다.
- 발사할 때 그 발사의 재발사 시간을 따로 보관하고, 진행도는 이 값으로 계산한다. 그러지 않으면 0.9초 대기 중에 0.6초로 바뀌었을 때 진행도가 뒤로 줄어 보인다.

**검토한 대안**

- **공격이 `UpgradeManager`를 직접 읽음:** 스크립트가 하나 줄어 더 단순하다. 하지만 사용자가 플레이어에 강화 컴포넌트를 두도록 정했다. 전투 코드가 레벨 계산을 모르는 장점도 있다.
- **매니저가 공격에 값을 넣어 줌:** 매니저가 씬 안의 공격 스크립트를 알아야 한다.

**결과**

- 좋아지는 점: 적용 시점 규칙이 "언제 읽는가"만으로 지켜진다.
- 감수할 점: 실행 중 에셋의 값을 인스펙터에서 바꾸면 다음 구매 때까지 전투에 반영되지 않는다.

---

## ADR-08. Repository와 초기화

**상태:** 승인

**배경**

- 원문의 순서는 강화 기획 데이터 → 플레이어 레벨 → 능력 초기화다. 지금은 서버와 로그인이 없다.
- 게임을 다시 시작하면 모든 강화가 처음 상태로 돌아간다(기획서 3장).
- Unity는 씬을 불러올 때 오브젝트마다 `Awake`와 `OnEnable`을 이어서 부른다. 그래서 카드의 `OnEnable`이 매니저의 `Awake`보다 먼저 실행될 수 있다.

**결정**

- `IUpgradeRepository`: `UpgradeSpec LoadSpec()`, `UpgradeLevels LoadLevels()`, `void SaveLevels(UpgradeLevels levels)`. 모두 동기 방식이다.
- `LocalUpgradeRepository`(일반 클래스)는 `UpgradeSpecData`에서 기획 데이터를 돌려주고, 레벨은 모두 1로 돌려준다. `SaveLevels`는 아무것도 하지 않으며 그 이유를 주석으로 남긴다.
- `UpgradeManager.Awake`가 다음 순서로 초기화한다.
  1. `LoadSpec` → 2. `LoadLevels` → 3. UseCase 생성 → 4. 획득 배율 적용
- 두 매니저에 `[DefaultExecutionOrder]`로 음수를 주어 다른 스크립트보다 먼저 초기화한다. `Wallet`은 필드에서 바로 만들어, 두 매니저 사이의 순서에 영향을 받지 않게 한다.
- 경험치는 저장소를 만들지 않고 0에서 시작한다.

**검토한 대안**

- **처음부터 비동기(UniTask):** 서버로 바꿀 때 인터페이스가 그대로다. 하지만 엔진 참조가 없는 `Domain`에 UniTask를 연결해야 하고, 실패와 재시도 방식이 정해지지 않아 형태가 맞을지 알 수 없다.
- **인터페이스 없이 로컬 클래스 하나:** 파일이 가장 적다. 하지만 서버로 바꿀 때 UseCase까지 고쳐야 하고, 테스트에서 저장소를 바꾸기 어렵다.

**결과**

- 좋아지는 점: "불러오는 중" 상태가 없다. 서버가 생기면 저장소와 매니저의 초기화만 바꾼다.
- 감수할 점: 서버로 바꿀 때 불러오기 메서드가 비동기로 바뀐다. 로그인 화면에서 불러오기를 마친 뒤 게임에 들어가는 구조를 전제로 한다.
- 다시 검토할 조건: 서버와 로그인을 만들 때.

---

## ADR-09. 피해의 수 표현과 올림

**상태:** 승인

**배경**

- 피해량 강화에는 상한이 없다. 메테오의 기본 피해 14에 1.22배씩 곱하면 약 96레벨에서 `int`의 한계(약 21억)를 넘는다.
- 비용과 피해는 올림한 정수다. 소수 오차 때문에 1 커지면 안 된다(기획서 8장).
- `Experience`는 비교와 내림에 `min(0.001, 1e-12 × max(1, 값))`의 오차를 허용한다.

**결정**

- 피해와 HP를 `double`로 바꾼다. 대상은 `MonsterData`, `Monster`, `MonsterRegistry`, `Meteor`, `UI_MonsterHealthBar`, `UI_DamageText`, `UI_DamageTextSpawner`다.
- `MonsterData`의 최대 HP는 `[Min]` 대신 `OnValidate`로 1 이상을 지킨다. `PlayerExperience`가 `double` 필드를 다루던 방식과 같다.
- 오차를 흡수하는 내림과 올림을 `Domain`의 정적 클래스 `Rounding`에 모은다. `Experience`, `UpgradeSpec`, `NumberFormatter`가 함께 쓴다. 오차 식은 `Experience`의 것을 그대로 옮긴다.
- 비용은 `첫 비용 × 증가율^(레벨 - 1)`을 매번 처음부터 계산해 올린다. 올린 값에 다시 곱하지 않는다.
- 단위 테스트에는 기획서 4장의 피해·비용 표, 마법서 비용(120, 228, 434), 정확히 정수가 되는 경우를 넣는다.

**검토한 대안**

- **`int` 유지, 최댓값에서 멈춤:** 가장 적게 고친다. 하지만 약 96레벨부터 구매해도 피해가 늘지 않는다.
- **`long`:** 소수 오차가 없다. 하지만 `double`과 같은 만큼 고치고도 약 200레벨에서 다시 한계에 닿는다.

**결과**

- 좋아지는 점: 성장 단계로 적 HP가 커져도 그대로 쓸 수 있다. 피해와 HP에는 정수만 들어가므로 HP에 소수가 섞이지 않는다.
- 감수할 점: 약 9,000조(2^53)를 넘으면 1 단위까지 정확하지 않다. 그 규모에서는 체감되지 않는다.
- 감수할 점: `double`의 최댓값(약 1.8e308)을 넘는 레벨에서는 계산할 수 없다. 피해는 약 3,500레벨이며, 그 비용이 1e250을 넘어 실제로 닿지 않는다.

---

## ADR-10. 단계별 마법 모습

**상태:** 승인

**배경**

- 1~3단계는 불덩이 한 발, 4~6단계는 보라색 미사일 세 발, 7단계는 2.5배 크기의 한 발이다. 세 발은 동시에 떨어지고 피해는 1회다(기획서 6장).
- 서버에서 받을 `UpgradeSpec`에는 프리팹을 담을 수 없다.
- `Meteor`는 착탄할 때 피해를 1회 요청하고, 폭발을 `반경 ÷ 1.54` 배율로 만든다. 파티클의 크기 모드는 `Meteor`와 `MeteorExplosion` 모두 `Hierarchy`다(`scalingMode: 0`).

**결정**

- `PlayerNormalAttack`의 `_meteorPrefab` 하나를 단계별 배열로 바꾸고, 1단계부터 순서대로 7칸을 연결한다. 단계가 배열보다 많으면 마지막 것을 쓴다.
- 프리팹은 `Assets/03_Prefabs/Skill/`에 둔다. 새 두 개는 `Meteor.prefab`의 Variant로 만든다.

| 단계 | 프리팹 | 내용 |
| --- | --- | --- |
| 1~3 | `Meteor` | 지금 그대로 |
| 4~6 | `MagicMissile` (새로 만듦) | `Missile`을 세 개로 늘리고 파티클 색을 보라색으로 바꾼다. 각각의 머리와 껍질을 `_headParticles`에 넣는다 |
| 7 | `GreatMeteor` (새로 만듦) | 루트 크기를 2.5배로 한다 |

- `Meteor` 스크립트에 흩어질 미사일 목록과 흩어지는 비율(0.5)을 추가한다. 발사할 때 미사일을 120도 간격으로 `반경 × 비율` 거리에 놓는다. 목록이 비어 있으면 지금처럼 가운데로 떨어진다.
- 폭발은 지금의 `MeteorExplosion`을 중심에서 한 번만 만든다. 색은 불꽃색 그대로다.
- 피해 요청은 `Meteor` 오브젝트마다 1회다. 세 발이 한 오브젝트 안에 있으므로 피해가 겹치지 않는다.

**검토한 대안**

- **프리팹 연결을 담은 ScriptableObject:** 여러 씬이 같은 연결을 쓸 수 있다. 하지만 지금 쓰는 곳이 하나뿐인데 스크립트와 에셋이 늘어난다.
- **프리팹 하나를 코드로 변경:** 프리팹이 하나로 끝난다. 하지만 파티클의 색과 크기를 코드로 바꿔야 하고 에디터에서 미리 볼 수 없다.

**결과**

- 좋아지는 점: 모습마다 에디터에서 따로 조정할 수 있고, 피해 규칙과 분리되어 있다.
- 감수할 점: 단계와 프리팹의 연결이 씬에 저장된다.
- **확인됨(구현 7단계):** 2.5배에서 꼬리와 불티도 함께 커지고 끊기지 않는다. 세 발은 간격이 4단계 3.64, 6단계 4.50이라 꼬리가 겹치지 않는다.

---

## ADR-11. 강화 카드

**상태:** 승인

**배경**

- 카드의 틀은 같고 설명 문구만 종류마다 다르다.
- `UI_UpgradeCard` 프리팹에는 `Button`, 이름, 설명, 비용, 꺼져 있는 `LockedOverlay`가 있고 스크립트는 없다. 하단 바의 순서는 마법 단계, 피해량, 마법서, 궁수, 전사다.
- 버튼을 비활성화하면 배경 이미지만 흐려진다(`Color Tint`의 대상이 배경 하나).
- 버튼의 Navigation이 `None`이라 클릭해도 선택되지 않는다(uGUI `Selectable.OnPointerDown` 확인). 그래서 클릭한 뒤 스페이스나 엔터를 눌러도 구매되지 않는다.

**결정**

- `UI_UpgradeCard` 스크립트를 카드 프리팹에 붙이고, 인스턴스마다 `UpgradeType`을 지정한다.
- 갱신은 두 가지로 나눈다.
  - `UpgradeManager.Changed`: 레벨, 설명, 비용, 활성 상태를 모두 갱신한다.
  - `Wallet.ExperienceChanged`: 활성 상태만 갱신한다. 구슬이 도착할 때마다 글자를 다시 만들지 않기 위해서다.
- 클릭은 `Button.onClick`으로 받는다. 카드 위에서 떼는 순간, 왼쪽 버튼에만 반응하므로 기획서의 구매 시점과 같다.
- 상태별 처리는 다음과 같다.

| 상태 | 버튼 | 모습 |
| --- | --- | --- |
| 구매 가능 | 켬 | 그대로 |
| 경험치 부족 | 끔 | 카드에 추가한 `CanvasGroup`의 투명도를 0.5로 낮춘다 |
| 최종 단계 | 끔 | 흐리게 하지 않는다. 레벨은 `Lv.max`, 비용 자리는 `최종 단계` |
| 동료 미해금 | 끔 | `LockedOverlay`를 켜고, 레벨과 설명 글자를 숨긴다 |

- 버튼의 `Disabled Color`를 흰색으로 바꾼다. 그대로 두면 최종 단계에서도 배경이 흐려지고, 경험치 부족에서는 두 번 흐려진다.
- 버튼을 꺼도 배경 이미지가 레이캐스트를 받으므로 클릭이 전장으로 넘어가지 않는다. 하단 바의 배경도 레이캐스트를 받아 카드 사이의 빈틈에서도 쏘지 않는다.
- 잠긴 카드는 인스펙터의 `_isLocked`로 표시한다. 켜져 있으면 잠금 표시만 하고 매니저를 읽지 않는다. 궁수와 전사만 켠다. 두 카드는 지금 설명 칸에 `Lv. 1`이 적혀 있고 잠금 덮개는 반투명(68%)이라, 설명 글자를 숨기지 않으면 레벨이 비쳐 보인다.
- 구매 성공 연출은 DOTween으로 카드 크기를 1.05배까지 키웠다가 되돌린다. 연달아 사면 처음부터 다시 재생하고, 카드가 파괴되면 함께 정리한다. 하단 바의 레이아웃은 자식의 크기 배율을 쓰지 않으므로(`m_ChildScaleWidth: 0`) 다른 카드가 밀리지 않는다.

**검토한 대안**

- **공통 부모와 종류별 자식 클래스:** 종류를 추가해도 기존 코드를 고치지 않는다. 하지만 문구 차이로 클래스가 다섯 개 생긴다.
- **`UI_UpgradeBar` 하나가 모두 관리:** 구독이 한 곳이다. 하지만 카드마다 참조를 모두 연결해야 해 실수하기 쉽다.

**결과**

- 좋아지는 점: 스크립트 하나와 프리팹 하나로 끝난다.
- 감수할 점: 강화 종류가 늘면 설명 문구의 분기가 늘어난다. 동료를 만들 때 `_isLocked`를 실제 해금 상태로 바꿔야 한다.

---

## ADR-12. 큰 수 표기

**상태:** 승인

**배경**

- 비용은 올리고, 보유 경험치·피해·획득 배율은 내려서 줄여 쓴다. 올려서 1,000이 되면 다음 단위로 넘긴다(기획서 5장).
- 전장의 데미지 숫자도 카드와 같은 방식으로 줄여 쓴다.
- 지금은 `Experience.ToString()` 안에만 있고 항상 내린다.

**결정**

- `Domain`의 정적 클래스 `NumberFormatter`에 `FormatFloor(double value)`와 `FormatCeil(double value)`를 둔다. 단위 이름과 자릿수 규칙은 기존 것을 옮긴다.
- 기존 코드는 1e15 이상에서 나눗셈 오차를 메우려고 값을 아주 조금(1e-13배) 올린 뒤 내린다. `FormatCeil`에서는 반대로 조금 내린 뒤 올려야 한다. 그대로 쓰면 정확히 1e24인 값이 한 자리 커진다. 1e15와 1e24 같은 단위 경계를 내림과 올림 모두 단위 테스트에 넣는다.
- `Experience.ToString()`은 `FormatFloor`를 부른다. 결과가 달라지면 안 되며, 기존 단위 테스트로 확인한다.

| 표시 | 방식 |
| --- | --- |
| 보유 경험치 | `Experience.ToString()` (내림) |
| 카드의 비용 | `FormatCeil` |
| 카드의 피해, 전장의 데미지 숫자 | `FormatFloor` |
| 획득 배율 | 배율 × 100을 `FormatFloor`로 쓰고 `%`를 붙인다 |

**검토한 대안**

- **`Experience`에 비용용 메서드만 추가:** 가장 적게 고친다. 하지만 피해와 배율을 표시하려면 경험치가 아닌 값을 `Experience`로 감싸야 한다.
- **UI용 표기 클래스를 따로 만듦:** 기존 코드를 건드리지 않는다. 하지만 같은 단위 규칙이 두 곳에 생긴다.

**결과**

- 좋아지는 점: 모든 숫자의 표기가 한 곳에서 정해진다. 올림이 단위를 넘기는 경우도 단위 테스트할 수 있다.
- 감수할 점: 동작하던 코드를 옮긴다.

---

## ADR-13. 카드 설명의 배치

**상태:** 승인

**배경**

- 설명 칸은 폭 197, 높이 28, 글자 크기 25이고 줄바꿈과 자동 크기 조절이 꺼져 있다. 넘치면 칸 밖으로 그려진다.
- 글꼴 수치로 계산한 폭은 다음과 같다(글자 크기 25 기준).

| 문구 | 폭 | 197에 맞는 크기 |
| --- | --- | --- |
| `경험치 획득 100% → 125%` | 약 282 | 약 17 |
| `피해 123.4K → 150.6K` | 약 247 | 약 19.9 |
| `재발사 0.9초 → 0.6초` | 약 224 | 약 22 |
| `피해 888.8aa → 888.8aa` | 약 292 | 약 16.9 |

- 글꼴 에셋에는 `→`를 포함해 쓰려는 글자가 모두 있다. 글꼴 아틀라스는 고정(`Static`)이라, 목록에 없는 글자를 새로 쓰면 표시되지 않는다.

**결정**

- 설명은 두 줄까지 쓰고 글자 크기를 17로 통일한다. 설명 칸의 폭은 201로 넓힌다. 질문할 때는 약 19로 안내했지만, 가장 긴 `피해 888.8aa → 888.8aa`가 19에서 약 222로 칸을 넘었다. 17에서는 약 199다.
- 카드 높이는 유지하고, 아이콘을 54에서 40으로 줄여 설명 칸에 약 48의 높이를 준다.
- 오른쪽 상단에 레벨 글자를 새로 추가한다.
- 마법 단계 카드의 문구는 현재 단계와 다음 단계의 스펙을 비교해 만든다. 피해가 바뀌면 첫 줄에 현재 범위, 둘째 줄에 피해를 쓴다. 다음이 최종 단계이면 첫 줄에 그 이름을 쓴다. 피해가 그대로면 바뀐 항목(재발사 또는 범위)만 쓴다. 이미 최종 단계이면 비교하지 않고 현재 이름만 쓴다. 결과는 기획서 5장의 표와 같다.

**검토한 대안**

- **한 줄, 글자 크기 자동 조절:** 배치를 바꾸지 않아 가장 간단하다. 하지만 카드마다 크기가 다르고, 큰 수에서는 11까지 작아진다.
- **한 줄, 문구를 줄임:** 글자가 크게 유지된다. 하지만 무엇이 바뀌는지 알기 어렵고 큰 수에서 다시 넘친다.

**결과**

- 좋아지는 점: 큰 수에서도 읽을 수 있다.
- 감수할 점: 아이콘이 작아진다.
- **확인됨(구현 6단계):** 1920×1080 게임 화면에서 네 가지 상태가 구별되고 글자를 읽을 수 있다. 화면을 보고 두 가지를 맞췄다. 비용 글자는 `경험치 420.6ab`가 칸을 약 1% 넘어 25에서 22로 줄였고, 잠금 자물쇠는 위로 올라간 이름을 가려 아이콘과 같은 크기(40)와 위치로 옮겼다.

---

## ADR-14. 기존 코드 정리와 테스트 기능

**상태:** 승인

**배경**

- 경험치의 원본이 `Wallet`으로, 공격 수치가 `UpgradeSpec`으로 옮겨 가면 기존 스크립트가 쓸모없어진다.
- `E` 키는 경험치 10,000 지급으로 바뀐다. 마법서 배율도 곱한다(기획서 7장).

**결정**

- 다음을 `.meta`와 함께 지운다.
  - `PlayerExperience`: 역할이 `Wallet`과 `CurrencyManager`로 나뉜다. 씬의 컴포넌트도 뗀다.
  - `NormalAttackData` 스크립트와 에셋: 1단계의 값이 `UpgradeSpec`에 있다. 두 곳에 두면 어긋난다. 이 에셋을 참조하는 곳은 `GameScene`의 `PlayerNormalAttack`뿐이다.
  - `TestExperienceSpender`
- `ExperienceOrbSpawner`는 `CurrencyManager.Instance.GainExperience`를 부른다. 중단 지급 때 매니저가 이미 파괴되었는지 확인하는 기존 방어는 유지한다.
- `UI_ExperienceView`는 `Wallet.ExperienceChanged`를 듣는다.
- `Test/TestExperienceGranter`를 만든다. `Update`에서 `Keyboard.current.eKey.wasPressedThisFrame`을 읽고 `CurrencyManager.Instance.GainExperience`로 10,000을 준다. 지급량은 직렬화 필드다. 다른 스크립트는 이 스크립트를 참조하지 않는다.

**검토한 대안**

- **`PlayerExperience`를 남겨 `CurrencyManager`를 감쌈:** 기존 연결을 고치지 않아도 된다. 하지만 받은 요청을 그대로 넘기는 중계 계층이 된다.
- **`TestExperienceSpender`를 고쳐 씀:** 파일이 그대로다. 하지만 소비라는 이름과 지급이라는 동작이 어긋난다.

**결과**

- 좋아지는 점: 경험치와 공격 수치가 각각 한 곳에만 있다.
- 감수할 점: 씬에서 연결을 여러 곳 고쳐야 한다. Missing Script가 남지 않는지 확인해야 한다.

---

## 스크립트 목록

모두 `Assets/02_Scripts/` 아래에 둔다. 굵게 표시한 것이 새로 만드는 것이다.

| 폴더 | 이름 | 책임 | 의존하는 대상 |
| --- | --- | --- | --- |
| Domain | **`Rounding`** | 소수 오차를 흡수하는 내림과 올림 | 없음 |
| Domain | **`NumberFormatter`** | 큰 수를 줄여 쓴 문자열로 바꾼다 | `Rounding` |
| Domain | `Experience` | 경험치 값과 소비 판단. 내림과 표기를 위 둘에 맡긴다 | `Rounding`, `NumberFormatter` |
| Domain | **`Wallet`** | 보유 재화의 원본. 지급, 소비, 알림 | `Experience` |
| Domain | **`UpgradeType`** | 강화 종류 | 없음 |
| Domain | **`UpgradeSpec`** (`MagicStageSpec` 등 포함) | 강화 기획 데이터와 비용·효과 계산 | `UpgradeType`, `Experience`, `Rounding` |
| Domain | **`UpgradeLevels`** | 강화 레벨의 원본 | `UpgradeType` |
| Domain | **`IUpgradeRepository`** | 기획 데이터와 레벨을 읽고 쓰는 약속 | `UpgradeSpec`, `UpgradeLevels` |
| UseCase | **`PurchaseUpgradeUseCase`** | 구매 한 번을 처리한다 | `UpgradeSpec`, `UpgradeLevels`, `Wallet`, `IUpgradeRepository` |
| Repository | **`LocalUpgradeRepository`** | 에셋에서 기획 데이터를 읽는 로컬 구현 | `IUpgradeRepository`, `UpgradeSpecData` |
| Datas | **`UpgradeSpecData`** | `UpgradeSpec`의 임시 값을 담는 에셋 | `UpgradeSpec` |
| Manager | **`CurrencyManager`** | 지갑을 보관하고, 배율을 곱해 지급한다 | `Wallet`, `Experience` |
| Manager | **`UpgradeManager`** | 초기화, 구매 진입점, 변경 알림 | `CurrencyManager`, `PurchaseUpgradeUseCase`, `LocalUpgradeRepository`, `UpgradeSpecData`, `UpgradeSpec`, `UpgradeLevels` |
| Player | **`PlayerUpgrade`** | 강화 결과를 전투 능력치로 바꿔 갖는다 | `UpgradeManager`, `UpgradeSpec`, `UpgradeLevels` |
| Player | `PlayerNormalAttack` | 조준과 발사. 능력치와 단계별 프리팹을 쓴다 | `PlayerUpgrade`, `Meteor`, `UI_AimCircle`, `MonsterRegistry` |
| Player | `Meteor` | 낙하와 착탄. 미사일을 흩어 놓는 기능을 추가한다 | `MonsterRegistry` |
| Player | `ExperienceOrbSpawner` | 지급 대상을 `CurrencyManager`로 바꾼다 | `CurrencyManager` 외 기존과 같음 |
| Monster | `MonsterData`, `Monster`, `MonsterRegistry` | HP와 피해를 `double`로 바꾼다 | 기존과 같음 |
| UI | **`UI_UpgradeCard`** | 카드 한 장의 표시와 구매 요청 | `UpgradeManager`, `CurrencyManager`, `UpgradeSpec`, `UpgradeLevels`, `Wallet`, `NumberFormatter` |
| UI | `UI_ExperienceView` | 지갑의 알림을 듣는다 | `CurrencyManager`, `Wallet` |
| UI | `UI_DamageText`, `UI_DamageTextSpawner`, `UI_MonsterHealthBar` | 피해와 HP를 `double`로 받는다. 데미지 숫자는 줄여 쓴다 | `UI_DamageText`만 `NumberFormatter` 추가 |
| Test | **`TestExperienceGranter`** | `E` 키로 경험치를 준다. 테스트용이다 | `CurrencyManager`, `Experience` |
| Tests/EditMode | **`NumberFormatterTests`**, **`UpgradeSpecTests`**, **`WalletTests`**, **`PurchaseUpgradeUseCaseTests`** | 규칙과 경계값을 확인한다 | 각 대상 |

지우는 것: `PlayerExperience`, `NormalAttackData`, `TestExperienceSpender`

**의존 방향** (화살표는 "알고 있다"는 뜻)

```txt
[UI]      UI_UpgradeCard ─────────┐        UI_ExperienceView ──┐
[Player]  PlayerNormalAttack      │        ExperienceOrbSpawner┤
             ↓                    ↓                            ↓
          PlayerUpgrade ──→ UpgradeManager ──────────→ CurrencyManager      [Manager]
                              │        │                       │
                              ↓        ↓                       │
       [UseCase] PurchaseUpgradeUseCase  LocalUpgradeRepository│ [Repository]
                              │               │                │
                              ↓               ↓                ↓
       [Domain]  UpgradeSpec, UpgradeLevels, IUpgradeRepository, Wallet, Experience
```

- 화살표는 모두 아래나 오른쪽을 향하며 순환이 없다. `CurrencyManager`는 강화를 모른다.
- `Domain`은 다른 어떤 계층도 모르고, `UseCase`는 `Domain`만 안다. 이 둘은 컴파일러가 막아 준다.
- 매니저는 플레이어와 UI를 모른다.

## 기획 규칙별 담당 결정

| 기획서 | 규칙 | 담당 |
| --- | --- | --- |
| 2장 | 수치를 코드 수정 없이 조절 | ADR-01 (밸런스), ADR-10 (흩어짐, 크기), ADR-11 (튀는 연출), ADR-14 (테스트 지급량) |
| 2장 | 궁수·전사 수치 | ADR-01 (이번 코드에는 넣지 않음) |
| 3장 | 클릭 한 번에 1레벨, 누르고 있어도 더 사지 않음 | ADR-11 (`Button.onClick`) |
| 3장 | 차감, 레벨 상승, 바로 적용, 확인 창 없음 | ADR-03, ADR-06 |
| 3장 | 되돌릴 수 없음 | ADR-04 (레벨을 내리는 기능을 만들지 않음) |
| 3장 | 실제 보유량으로 판단, 날아오는 구슬 제외 | ADR-03, ADR-04 |
| 3장 | 레벨 1에서 시작, 다시 시작하면 처음 상태 | ADR-08 |
| 3장 | 마법은 7단계가 끝, 나머지는 상한 없음 | ADR-01 |
| 3장 | 비용 계산과 올림 | ADR-01, ADR-09 |
| 3장 | 누른 카드 위에서 떼는 순간 구매, 뗄 때의 상태로 판단 | ADR-11 |
| 3장 | 연달아 클릭하면 클릭마다 판단, 구슬 도착과 겹치면 순서대로 | ADR-03 (모두 메인 스레드에서 차례로 실행) |
| 3장 | 비활성·잠긴 카드와 바의 배경을 클릭해도 쏘지 않음 | ADR-11 |
| 3장 | 카드에서 누른 채 전장으로 옮기면 발사 | 기존 `PlayerNormalAttack`의 동작. 바뀌는 것 없음 |
| 3장 | 마우스로만 구매 | ADR-11 (Navigation 꺼짐) |
| 4장 | 순서대로 구매, 단계의 값으로 교체 | ADR-01, ADR-07 |
| 4장 | 실제 피해 계산과 올림, 단계가 올라도 레벨 유지 | ADR-01, ADR-04, ADR-09 |
| 4장 | 마법서는 경험치 배율만, 구슬이 도착할 때의 배율 | ADR-05 |
| 4장 | 이미 가진 경험치는 늘지 않음 | ADR-05 (지급할 때만 곱함) |
| 4장 | 궁수·전사 강화 규칙 | 범위 밖. 동료 기능에서 다룬다 |
| 4장 | 떨어지던 마법, 진행 중인 대기, 조준 원의 적용 시점 | ADR-07 |
| 5장 | 카드 순서, 레벨 위치, 설명, 비용 | ADR-11, ADR-13 |
| 5장 | 마법 단계도 `Lv.`로 표시, 최대치는 `Lv.max` | ADR-01 (`IsMaxLevel`), ADR-11 |
| 5장 | 단계별 설명 문구, 두 줄 표시 | ADR-13 |
| 5장 | 카드의 피해는 실제 피해, 다른 카드를 사도 갱신 | ADR-01, ADR-06 |
| 5장 | 카드의 네 가지 상태, 경험치가 바뀌면 바로 갱신 | ADR-11 |
| 5장 | 줄여 쓰기, 비용은 올림, 데미지 숫자도 같은 방식 | ADR-12 |
| 6장 | 구매 성공 연출 | ADR-06, ADR-11 |
| 6장 | 단계별 마법 모습, 세 발 동시 착탄, 피해 1회 | ADR-10 |
| 6장 | 시전 연출은 모든 단계에서 같음 | 공격 ADR-10. `PlayerCastVisual`이 마법 단계를 구분하지 않고 같은 연출을 재생한다(2026-12-24 변경). 이전에는 시전 연출이 구현되어 있지 않아 이번에 만들지 않기로 했다 |
| 7장 | `E` 키 지급, 기존 소비 테스트 제거 | ADR-14 |
| 7장 | 해골 HP는 5 유지 | 값은 그대로 두고 형식만 바꾼다(ADR-09) |
| 8장 | 기획 데이터 클래스화, 불러오는 순서 | ADR-01, ADR-08 |
| 8장 | 큰 피해와 올림 오차 | ADR-09 |

## 나중 확장이 막히지 않는지 확인

이번에 만들지 않으며, 이를 위한 구조도 추가하지 않는다.

| 확장 | 확인 결과 |
| --- | --- |
| Jam과 동료 해금 | `Wallet`에 Jam을 추가하고 해금 UseCase를 만들면 된다. 매니저가 씬이 바뀌어도 유지되므로 아웃게임과 인게임이 같은 상태를 본다 |
| 동료 강화 | `UpgradeType`, `UpgradeSpec`, `UpgradeLevels`에 항목을 추가하고 카드의 `_isLocked`를 해금 상태로 바꾸면 된다. 구매 흐름은 그대로다 |
| 서버의 기획 데이터와 레벨 | `IUpgradeRepository`의 서버 구현을 만들고 매니저의 초기화를 비동기로 바꾼다 |
| 서버의 구매 판정 | UseCase의 순서를 바꿔야 한다(ADR-03) |
| 경험치 저장 | `Wallet`의 시작값을 받는 방법과 저장소가 필요하다 |
| 성장 단계 | 적 HP가 `double`이라 크게 늘어도 된다 |
| 밸런스 조정 | 서버 DB의 수치를 고친다. 다음 로그인부터 반영된다. 에디터 테스트용인 `UpgradeSpecData` 에셋도 같은 값으로 맞춘다(2026-12-24 변경). 이전에는 에셋만 고쳤다 |

## 구현 순서와 확인 방법

각 단계는 앞 단계를 확인한 뒤 시작한다.

| 순서 | 작업 | 확인 방법 |
| --- | --- | --- |
| 1 | `Rounding`, `NumberFormatter`, `Experience` 정리 (ADR-09, 12) | 기존 `ExperienceTests`가 고치지 않고 모두 통과한다. `FormatCeil`이 1,299를 `1.3K`, 999,999를 `1M`으로 쓴다 |
| 2 | `UpgradeSpec`, `UpgradeLevels`, `Wallet`, Repository 인터페이스, UseCase, `UpgradeSpecData` (ADR-01~04, 08) | 단위 테스트가 통과한다: 기획서 4장의 표, 마법 비용 합계 62,150, 부족할 때 변화 없음, 7단계에서 거절, 성공했을 때만 저장 요청. 에셋의 값이 인스펙터에 보이고 저장된다. slnx에 `UseCase`가 들어간다 |
| 3 | 피해와 HP를 `double`로 변경 (ADR-09) | 해골이 지금처럼 두 번 맞아야 죽는다. `SkeletonWarriorData`와 `TestBossSkeletonData`의 HP가 그대로 남아 있다 |
| 4 | 매니저, 로컬 저장소, 경험치 연결 교체, `E` 키 지급 (ADR-05, 08, 14) | 구슬이 도착하면 1, `E`를 누르면 10,000이 오른다. 씬과 프리팹에 Missing Script가 없다. 플레이를 끝낼 때 예외가 없다 |
| 5 | `PlayerUpgrade`와 공격 연결, `NormalAttackData` 제거 (ADR-07) | 시작할 때의 공격이 지금과 같다(피해 4, 반경 3.2, 0.9초) |
| 6 | 강화 카드 (ADR-06, 11, 13) | 아래 "카드 확인"을 통과한다 |
| 7 | 단계별 마법 모습 (ADR-10) | 4단계에서 보라색 세 발이 동시에 떨어지고 데미지 숫자가 해골마다 하나만 뜬다. 6단계에서 간격이 넓어진다. 7단계의 운석이 눈에 띄게 크다. 폭발이 조준 원과 맞는다 |
| 8 | WebGL 빌드 확인 | 브라우저에서 4~7단계를 다시 확인한다 |

**카드 확인**

- 경험치 0에서 세 카드가 모두 비활성이고, 궁수와 전사는 잠겨 있다. 일반 해골 10마리를 잡으면 피해량 카드만 활성화된다. 보스 대용 해골은 125를 주어 마법서까지 살 수 있으므로 잡지 않는다.
- 피해량을 사면 경험치가 10 줄고 `Lv. 2`, `피해 5 → 6`, 비용 12가 되며, 해골이 한 방에 죽는다. 마법 단계 카드는 그대로 `재발사 0.9초 → 0.6초`다.
- 3단계에서 `범위 4.2` / `피해 …`가 보이고, 피해량을 사면 이 카드의 피해도 바뀐다.
- 7단계에서 `Lv.max`와 `최종 단계`가 보이고 흐려지지 않으며, 클릭해도 변화가 없다.
- 마법서를 산 직후 날아오던 구슬이 늘어난 배율로 들어온다. `E`를 누르면 12,500이 오른다.
- 재발사 대기 중에 2단계를 사도 조준 원의 진행도가 뒤로 줄지 않는다. 카드 위에서는 조준 원이 숨고 0.9초는 짧으므로, 확인할 때만 에셋의 1단계 재발사 시간을 5초쯤으로 늘린다.
- 궁수와 전사 카드에 `Lv. 1`이 비쳐 보이지 않는다.
- 비활성 카드, 잠긴 카드, 카드 사이의 빈틈을 클릭해도 마법이 나가지 않는다. 카드를 클릭한 뒤 스페이스나 엔터를 눌러도 구매되지 않는다.

**지금 환경에서 재현하기 어려운 상황**

- 씬 이동: 아웃게임 씬이 없으므로, 플레이 중에 `GameScene`을 다시 불러와 확인한다. 레벨과 경험치가 유지되고, `Managers` 오브젝트가 하나뿐이며, 공격과 카드가 유지된 레벨로 시작한다. 구슬이 날아가는 중에도 다시 불러와, 남은 구슬의 값이 정확히 한 번만 더해지는지 본다. 이제 지갑이 씬보다 오래 남기 때문이다.
- 큰 수: 테스트 지급량을 인스펙터에서 크게 바꿔 카드의 글자가 칸을 넘지 않는지 확인한다.

## 미확인 항목과 위험

| 항목 | 현재 아는 것 | 확인할 시점 |
| --- | --- | --- |
| 엔진 참조가 없는 어셈블리의 클래스 직렬화 | **확인됨:** `UpgradeSpecData.asset`에 7단계와 반복 강화 값이 모두 저장된다. 2단계 비용을 777로 바꿔 저장하고 다시 임포트하면 777이 읽혔고, 150으로 되돌렸다. 직렬화 필드도 인스펙터 표시 대상으로 잡힌다. 필드를 옮겨 담는 대안은 필요 없다 | 구현 2단계 (확인함) |
| `int`에서 `double`로 바꾼 뒤의 에셋 값 | **확인됨:** `SkeletonWarriorData`와 `TestBossSkeletonData`의 HP가 모두 5로 읽힌다. 씬과 프리팹에는 HP를 덮어쓴 값이 없다. 일반 해골은 5 → 1 → 사망으로 두 번 맞아야 죽는다 | 구현 3단계 (확인함) |
| 씬을 다시 불러올 때의 중복 매니저 | **확인됨:** 구슬 12·13·21개가 날아가는 중에 `GameScene`을 세 번 다시 불러왔다. 매번 매니저가 하나만 남고, 지갑이 유지되며, 날던 구슬의 값(12·13·138)이 정확히 한 번만 더해졌다. 경험치 표시, 공격 능력치, 카드도 유지된 레벨로 시작하고, 다시 불러온 뒤 카드를 한 번 클릭하면 1레벨만 오른다 | 구현 4·5·6단계 (확인함) |
| 종료할 때의 이벤트 해제 | **확인됨:** 구슬 19개가 날아가는 중에, 그리고 카드와 `PlayerUpgrade`가 켜진 상태에서 에디터 플레이를 끝내도 콘솔에 에러와 경고가 없다. 빌드된 앱의 종료는 확인하지 않았다 | 구현 4·5·6단계 (확인함) |
| 카드의 실제 모습 | **확인됨:** 피해량을 약 330번, 마법서를 약 110번 사며 카드의 모든 글자가 칸 안에 들어오는지 재었다. 가장 넓은 것은 설명 칸의 약 98%(`피해 240.8aa → 293.8aa`)였다 | 구현 6단계 (확인함) |
| 2.5배 운석과 세 발의 모습 | **확인됨:** 1·4·6·7단계를 쏘아 화면으로 보았다. 세 발은 조준 원의 중심에서 고르게 흩어져 동시에 떨어지고, 피해는 해골마다 1회, 폭발은 1개다. 폭발의 좌우 폭은 조준 원과 맞는다. 폭발이 반구 모양이라 화면 위쪽으로는 원보다 조금 나와 보이며 1단계도 같다 | 구현 7단계 (확인함) |
| 0.4초 연사와 넓은 범위의 성능 | **에디터는 확인됨:** 테스트 해골 약 30마리에 누르고 연사할 때 평균 프레임 시간은 1단계 11.1ms, 4단계 12.6ms, 6단계 12.0ms, 7단계 11.7ms다. 가장 긴 프레임은 6단계의 23.7ms였다. 떠 있는 운석은 1단계 3개, 6·7단계 7개다(파괴를 기다리는 것 포함). 해골 150마리와 WebGL은 **미확인** | 구현 7단계 (에디터 확인함), WebGL은 8단계 |
| pre-commit의 새 어셈블리 검사 | **확인됨:** 프로젝트 파일을 다시 생성하자 slnx에 `UseCase.csproj`가 들어갔고, 훅과 같은 `dotnet format` 명령이 통과했다. 새 asmdef를 받은 PC에서는 Unity가 프로젝트 파일을 다시 생성해야 한다 | 구현 2단계 (확인함) |
| WebGL 빌드 | 이전 기능에서도 확인을 건너뛰었다 | 구현 8단계 |
