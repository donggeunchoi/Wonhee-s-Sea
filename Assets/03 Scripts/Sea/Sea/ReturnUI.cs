using UnityEngine;
using UnityEngine.EventSystems;

public class ReturnUI : MonoBehaviour
{
    [SerializeField] private DungeonManager _dungeonManager;
    [SerializeField] private DepthCalculator _depthCalculator;
    [SerializeField] private GameObject _returnPanel;

    private const float ReturnMaxDepth = 1f;
    private bool _wasBelowReturnZone;

    private void LateUpdate()
    {
        if( _returnPanel == null || _depthCalculator == null || _dungeonManager == null )
            return;

        if( _returnPanel.activeSelf )
        {
            if( !_dungeonManager.IsReturnConfirmationPending )
                _returnPanel.SetActive( false );

            return;
        }

        if( _depthCalculator.CurrentDepth > ReturnMaxDepth )
        {
            _wasBelowReturnZone = true;
            return;
        }

        if( !_wasBelowReturnZone || !_dungeonManager.PauseForReturnConfirmation() )
            return;

        _wasBelowReturnZone = false;
        EventSystem.current?.SetSelectedGameObject( null );
        _returnPanel.SetActive( true );
    }

    private void OnDisable()
    {
        if( _returnPanel != null && _returnPanel.activeSelf )
            OnClickCancel();
    }

    public void OnClickConfirm()
    {
        _returnPanel.SetActive( false );
        _dungeonManager.RequestReturn();
    }

    public void OnClickCancel()
    {
        _returnPanel.SetActive( false );
        if( _dungeonManager != null )
            _dungeonManager.CancelReturnConfirmation();
    }
}
