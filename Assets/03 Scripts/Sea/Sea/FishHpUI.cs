using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FishHpUI : MonoBehaviour
{
    [SerializeField] private Image _fillImage;
    [SerializeField] private float _visibleTime = 2f;
    [SerializeField, Min(0.01f)] private float _fillAnimationDuration = 0.2f;

    private FishStats _stats;
    private Coroutine _hideRoutine;
    private float _targetFill = 1f;

    public void Init(FishStats stats)
    {
        if (_stats != null)
            _stats.OnDamaged -= OnDamaged;

        _stats = stats;

        if (_stats == null)
        {
            enabled = false;
            return;
        }

        _stats.OnDamaged += OnDamaged;

        _targetFill = 1f;
        if (_fillImage != null)
            _fillImage.fillAmount = _targetFill;

        gameObject.SetActive(false);
    }

    private void OnDamaged(float current, float max)
    {
        if (_fillImage == null) return;
        if (max <= 0f) return;

        _targetFill = Mathf.Clamp01(current / max);

        gameObject.SetActive(true);

        if (_hideRoutine != null)
            StopCoroutine(_hideRoutine);

        _hideRoutine = StartCoroutine(C_HideAfterDelay());
    }

    private void Update()
    {
        if (_fillImage == null || _fillImage.fillAmount == _targetFill)
            return;

        _fillImage.fillAmount = Mathf.MoveTowards(
            _fillImage.fillAmount, _targetFill, Time.deltaTime / Mathf.Max(0.01f, _fillAnimationDuration));
    }

    private IEnumerator C_HideAfterDelay()
    {
        yield return new WaitForSeconds(_visibleTime);

        gameObject.SetActive(false);
        _hideRoutine = null;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (_hideRoutine != null)
            StopCoroutine(_hideRoutine);

        _hideRoutine = null;
    }

    private void OnDestroy()
    {
        if (_stats != null)
            _stats.OnDamaged -= OnDamaged;
    }
}
