using System;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Aviso de ATAQUE PESADO — genérico para todos os enemies Humanoid (Satanon, e futuros).
    ///
    /// Colocar na RAIZ do enemy (mesmo GameObject do Animator, como o SatanoController).
    ///
    /// Como funciona:
    ///   1) Preenche o array "Heavy Attack Names" com os nomes dos ataques fortes
    ///      (ex.: "Sat_Attack2" ou apenas "Attack2" — o matching é parcial e
    ///      insensível a maiúsculas).
    ///   2) O controller do enemy informa o nome do ataque no início de cada golpe:
    ///      automaticamente (SatanoController já chama SetAttackName no EnterAttack) OU
    ///      por Animation Event "SetAttackName" com parâmetro String nos clips.
    ///   3) Quando a EnemyWeaponHitbox desse enemy acerta o Player e o golpe atual é
    ///      pesado, o PlayerHealth:
    ///        - NÃO anula o dano pelo block (aplica a redução BlockDamageReduction do escudo);
    ///        - causa KNOCKDOWN mesmo com o block ativo.
    ///
    /// Não depende de nenhum enemy específico: qualquer controller humanoid pode usá-lo.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyHeavyAttack : MonoBehaviour
    {
        [Header("Ataques Pesados")]
        [Tooltip("Nomes dos ataques fortes (Element +). Matching parcial e insensível a maiúsculas: " +
                 "\"Sat_Attack2\" e \"Attack2\" dão o mesmo resultado. O nome do golpe atual é informado " +
                 "pelo controller (SetAttackName) ou por Animation Event com String.")]
        [SerializeField] private string[] heavyAttackNames = new string[0];

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        private string _currentAttackName;
        private bool _currentIsHeavy;

        /// <summary>Nome do ataque informado para o golpe atual (útil para debug/UI).</summary>
        public string CurrentAttackName => _currentAttackName;

        /// <summary>true quando o golpe atual é um ataque pesado (consta em heavyAttackNames).</summary>
        public bool IsHeavyAttackActive => _currentIsHeavy;

        /// <summary>
        /// Informa o nome do ataque que vai começar. Chamar no início de cada golpe
        /// (SatanoController faz isso automaticamente; ou via Animation Event com String).
        /// </summary>
        public void SetAttackName(string attackName)
        {
            _currentAttackName = attackName;
            _currentIsHeavy = MatchesHeavyAttack(attackName);

            if (debugLogs && _currentIsHeavy)
                Debug.Log($"[{nameof(EnemyHeavyAttack)}] Ataque PESADO iniciado: '{attackName}'.", this);
        }

        /// <summary>Limpa o golpe atual (ex.: no fim do ataque). Opcional — o próximo golpe reescreve.</summary>
        public void ClearAttackName()
        {
            _currentAttackName = null;
            _currentIsHeavy = false;
        }

        /// <summary>Matching parcial e insensível a maiúsculas nos dois sentidos.</summary>
        private bool MatchesHeavyAttack(string attackName)
        {
            if (string.IsNullOrEmpty(attackName) || heavyAttackNames == null)
                return false;

            for (int i = 0; i < heavyAttackNames.Length; i++)
            {
                string candidate = heavyAttackNames[i];
                if (string.IsNullOrEmpty(candidate)) continue;

                if (attackName.IndexOf(candidate, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    candidate.IndexOf(attackName, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }
    }
}
