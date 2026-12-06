namespace MolimoByLulucaGameDev
{
    /// <summary>Contrato comum de playback para VFX instanciados em runtime (play limpo e idempotente).</summary>
    public interface IVfxPlayback
    {
        void Play();
    }
}
