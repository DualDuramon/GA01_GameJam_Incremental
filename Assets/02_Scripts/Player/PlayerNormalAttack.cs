using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// 마우스가 가리키는 바닥을 조준하고, 발사 조건과 재발사 대기를 관리한다.
/// 레이는 Ground 레이어만 검사하므로 해골·받침대·마법사는 통과한다.
/// </summary>
public class PlayerNormalAttack : MonoBehaviour
{
    [SerializeField] private PlayerUpgrade _upgrade;
    [SerializeField] private Camera _camera;
    [SerializeField] private CameraShaker _cameraShaker;
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private UI_AimCircle _aimCircle;
    [Tooltip("마법 단계별 프리팹. 1단계부터 순서대로 넣는다. 단계가 더 많으면 마지막 것을 쓴다.")]
    [SerializeField] private Meteor[] _meteorPrefabs;
    [SerializeField] private MonsterRegistry _monsterRegistry;
    [SerializeField] private PlayerCastVisual _castVisual;

    private readonly List<Meteor> _fallingMeteors = new();

    private float _nextFireTime;

    // 마지막 발사의 재발사 시간. 대기 중에 강화를 사도 진행도가 뒤로 줄지 않게 한다.
    private float _currentCooldown;

    private void Update()
    {
        if (TryUpdateAim(out Vector3 aimPoint))
        {
            TryFire(aimPoint);
        }
    }

    /// <summary>
    /// 잠그면 조준 원을 숨기고, 떨어지던 마법을 피해 없이 없앤다.
    /// </summary>
    public void SetLocked(bool isLocked)
    {
        enabled = !isLocked;

        if (!isLocked)
            return;

        _aimCircle.Hide();
        RemoveLandedMeteors();

        foreach (Meteor meteor in _fallingMeteors)
        {
            meteor.Cancel();
        }

        _fallingMeteors.Clear();
    }

    private bool TryUpdateAim(out Vector3 aimPoint)
    {
        aimPoint = default;
        bool isValid = false;
        Mouse mouse = Mouse.current;

        if (mouse != null)
        {
            Vector2 screenPosition = mouse.position.ReadValue();

            bool isInsideScreen = screenPosition.x >= 0f
                && screenPosition.y >= 0f
                && screenPosition.x <= Screen.width
                && screenPosition.y <= Screen.height;
            bool isOverUi = EventSystem.current != null
                && EventSystem.current.IsPointerOverGameObject();

            if (isInsideScreen && !isOverUi)
            {
                Ray ray = _camera.ScreenPointToRay(screenPosition);
                if (Physics.Raycast(ray, out RaycastHit hit, _camera.farClipPlane, _groundLayer))
                {
                    aimPoint = hit.point;
                    isValid = true;
                }
            }
        }

        if (isValid)
        {
            float remaining = _nextFireTime - Time.time;
            float progress = remaining > 0f ? 1f - Mathf.Clamp01(remaining / _currentCooldown) : 1f;
            _aimCircle.Show(aimPoint, _upgrade.Radius, progress);
        }
        else
        {
            _aimCircle.Hide();
        }

        return isValid;
    }

    private void TryFire(Vector3 aimPoint)
    {
        if (Time.time < _nextFireTime)
            return;

        // "누르고 있음"만 보면 한 프레임 안에 눌렀다 뗀 클릭을 놓칠 수 있다.
        ButtonControl leftButton = Mouse.current.leftButton;
        if (!leftButton.wasPressedThisFrame && !leftButton.isPressed)
            return;

        _currentCooldown = _upgrade.Cooldown;
        _nextFireTime = Time.time + _currentCooldown;

        var launchData = new MeteorLaunchData(
            aimPoint,
            _upgrade.Damage,
            _upgrade.Radius,
            _upgrade.FallDuration,
            _monsterRegistry,
            _cameraShaker);

        int prefabIndex = Mathf.Min(_upgrade.MagicStage, _meteorPrefabs.Length) - 1;
        Meteor meteor = Instantiate(_meteorPrefabs[prefabIndex]);
        meteor.Launch(launchData);

        RemoveLandedMeteors();
        _fallingMeteors.Add(meteor);

        _castVisual.Play(aimPoint, _currentCooldown);
        SoundManager.Instance.Play(SfxType.MagicStart);
    }

    // 착탄한 마법은 남은 불티가 꺼진 뒤 스스로 파괴되므로 더 기억하지 않는다.
    private void RemoveLandedMeteors()
    {
        _fallingMeteors.RemoveAll(meteor => meteor == null || meteor.HasLanded);
    }
}
