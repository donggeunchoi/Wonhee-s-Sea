using UnityEngine;

public class ReturnUI : MonoBehaviour
{
    [SerializeField] private GameObject _returnButton;
    [SerializeField] private DepthCalculator _depthCalculator;

    private const float ReturnMaxDepth = 1f;

    private void LateUpdate()
    {
        if (_returnButton == null || _depthCalculator == null) return;

        bool canReturn = _depthCalculator.CurrentDepth <= ReturnMaxDepth;
        if (_returnButton.activeSelf != canReturn)
            _returnButton.SetActive(canReturn);
    }
}
