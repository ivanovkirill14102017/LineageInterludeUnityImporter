using UnityEngine;

[DisallowMultipleComponent]
public sealed class L2PlayerAnimationStateController : MonoBehaviour
{
    public L2PlayerCharacterArchetypeAsset Archetype;
    public L2PlayerEquipmentVisual Equipment;
    public Animator Animator;

    public bool IsSitting;
    public bool IsInCombat;
    public bool IsRunning;
    public bool IsCasting;
    public bool IsAttacking;
    public bool UseCustomAnimation;
    public int CustomAnimationIndex;
    public bool LoopCustomAnimation;

    private PlayerAnimationStateMachine _stateMachine;

    public string[] GetAnimationNames() => PlayerAnimationStateMachine.GetAnimationNames(Archetype);

    public void SetRunning(bool value)
    {
        if (IsRunning == value) return;
        IsRunning = value;
        Refresh();
    }

    public void Refresh()
    {
        if (!Application.isPlaying || Archetype?.BaseAsset == null || Animator == null || Equipment == null)
            return;
        if (_stateMachine == null || !_stateMachine.Matches(Archetype, Animator))
            _stateMachine = new PlayerAnimationStateMachine(Archetype, Animator);
        var request = new PlayerAnimationRequest(Equipment.AnimationClass, IsSitting,
            IsInCombat, IsRunning, IsCasting, IsAttacking, UseCustomAnimation,
            CustomAnimationIndex, LoopCustomAnimation);
        _stateMachine.Refresh(request);
        IsAttacking = request.IsAttacking;
    }

    private void OnEnable() => Refresh();
    private void OnValidate() => Refresh();
    private void Update() => Refresh();
}
