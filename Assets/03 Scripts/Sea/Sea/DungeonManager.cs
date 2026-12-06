using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DungeonManager : MonoBehaviour
{
    [SerializeField] private PlayerRoot _player;
    [SerializeField] private DungeonResultUI _resultUI;

    private List<int> _settledFish;
    private bool _returning;
    private float _previousTimeScale;

    private bool _inputWasEnabled;
    private bool _combatInputWasEnabled;

    public bool IsReturnConfirmationPending { get; private set; }

    public bool PauseForReturnConfirmation()
    {
        if( _settledFish != null || IsReturnConfirmationPending || Time.timeScale <= 0f )
            return false;

        _previousTimeScale = Time.timeScale;
        IsReturnConfirmationPending = true;
        Time.timeScale = 0f;
        _inputWasEnabled = _player.Input != null && _player.Input.enabled;
        if( _inputWasEnabled )
            _player.Input.enabled = false;
        _combatInputWasEnabled = _player.CombatInput != null && _player.CombatInput.enabled;
        if( _combatInputWasEnabled )
            _player.CombatInput.enabled = false;

        return true;
    }

    public void CancelReturnConfirmation()
    {
        if( !IsReturnConfirmationPending )
            return;

        IsReturnConfirmationPending = false;
        Time.timeScale = _previousTimeScale;
        if( _inputWasEnabled && _player.Input != null )
            _player.Input.enabled = true;
        if( _combatInputWasEnabled && _player.CombatInput != null )
            _player.CombatInput.enabled = true;
    }

    private void Start()
    {
        _player.Stats.OnDied += HandlePlayerDied;
        if (_player.Stats.IsDead)
            HandlePlayerDied();
    }

    public void RequestReturn()
    {
        FinishDive(died: _player.Stats.IsDead || _player.Stats.CurrentHp <= 0f);
    }

    private void HandlePlayerDied()
    {
        FinishDive(died: true);
    }

    private void FinishDive(bool died)
    {
        if (_settledFish != null) return;

        _settledFish = new List<int>();
        if( !IsReturnConfirmationPending )
            _previousTimeScale = Time.timeScale;

        IsReturnConfirmationPending = false;
        Time.timeScale = 0f;

        if (_player.CombatInput != null) _player.CombatInput.enabled = false;
        if (_player.Input != null) _player.Input.enabled = false;
        if (_player.Movement != null) _player.Movement.enabled = false;
        if (_player.Oxygen != null) _player.Oxygen.enabled = false;
        if (_player.Attack != null) _player.Attack.enabled = false;

        var inventory = _player.Inventory;
        if (died)
            inventory.LoseFishPercent(0.9f);

        _settledFish.AddRange(inventory.FishList);
        _resultUI.Show(_settledFish.Count, inventory.CurrentWeight, inventory.MaxWeight);
    }

    public void ReturnToTown()
    {
        if( _settledFish == null || _returning )
            return;

        var user = UserManager.Ins;
        var backend = BackendManager.Ins;
        if( user == null || backend == null || backend.IsBackendLoggedIn == false || backend.IsGameDataReady == false )
            return;

        _returning = true;

        for( int i = _settledFish.Count - 1; i >= 0; i-- )
        {
            int id = _settledFish[ i ];
            if( user.AddDungeonFish( id, 1 ) == false )
            {
                Debug.LogWarning( $"던전 어획 정산 대기. FishID: {id}" );
                continue;
            }

            _settledFish.RemoveAt( i );
            string fishId = id.ToString();
            backend.OnTossFish.OnNext( fishId );
        }

        user.AdvanceMainQuest();
        bool isCheckpointSaved = backend.TrySaveCheckpoint();
        if( _settledFish.Count > 0 || isCheckpointSaved == false )
        {
            _returning = false;
            return;
        }

        SceneManager.LoadScene( "TownScene_Stage1" );
    }

    private void OnDestroy()
    {
        if (_player?.Stats != null)
            _player.Stats.OnDied -= HandlePlayerDied;

        if (_settledFish != null || IsReturnConfirmationPending)
            Time.timeScale = _previousTimeScale;
    }
}
