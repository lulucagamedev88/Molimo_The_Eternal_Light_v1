using System;

namespace MolimoByLulucaGameDev
{
    [Serializable]
    public struct GuardianStatSnapshot
    {
        public int attack;
        public int defense;
        public int resonance;
        public float agilityMultiplier;
    }

    /// <summary>
    /// Contrato de integração entre o módulo de Equipamento e o sistema real de atributos de Kim.
    /// </summary>
    public interface IKimStatsProvider
    {
        GuardianStatSnapshot GetBaseStats();
        void ApplyEquipmentModifiers(GuardianStatSnapshot totalStats);
    }
}
