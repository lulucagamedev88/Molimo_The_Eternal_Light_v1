namespace MolimoByLulucaGameDev
{
    public interface IUIKitGamepadMovement
    {
        bool IsActive { get; }
        void SetActive(bool active);
    }

    public interface IUIKitGamepadCombat
    {
        bool CombatAllowed { get; }
        void SetCombatAllowed(bool allowed);
    }
}
