namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Personagens que podem ser INTERROMPIDAS por um Clash de espadas.
    ///
    /// O PlayerSwordClashController e o EnemySwordClashController (na espada de cada lutador)
    /// disparam o Trigger "Clash" no Animator do SEU personagem, mas os locks de
    /// movimento/física definidos em CÓDIGO durante o
    /// ataque (PlayerCombat.movementLockTimer, SatanoController.movementLocked, etc.)
    /// continuariam a correr até ao fim do golpe original — o personagem ficava
    /// parado em idle e vulnerável depois do Clash.
    ///
    /// Quem implementar esta interface expõe um InterruptAttack() que termina o golpe
    /// em curso: liberta os locks, fecha a janela de hit e devolve o controlo.
    /// Implementado pelo PlayerCombat e pelos controllers dos enemies (ex.: SatanoController) —
    /// funciona para todos os enemies humanoid que implementem a interface.
    /// </summary>
    public interface IClashInterruptible
    {
        /// <summary>Termina imediatamente o ataque em curso (chamado pelo Clash).</summary>
        void InterruptAttack();
    }
}
