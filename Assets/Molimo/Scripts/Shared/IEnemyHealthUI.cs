using System;

namespace MolimoByLulucaGameDev
{

    /// <summary>
    /// Contrato de vida para a UI de inimigos (EnemyHealthUIController). Qualquer inimigo que
    /// o implemente (SatanoController, KankroptController, futuros humanoids e spiders) fica
    /// automaticamente compatível com a barra de vida de mundo, sem acoplamento ao tipo concreto.
    /// </summary>
    public interface IEnemyHealthUI
    {
        event Action<float, float> OnHealthChanged;
        event Action OnDeath;
        float CurrentHealth { get; }
        float MaxHealth { get; }
    }
}
