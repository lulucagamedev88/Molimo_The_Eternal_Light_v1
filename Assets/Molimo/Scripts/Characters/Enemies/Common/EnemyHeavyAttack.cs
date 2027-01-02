using System;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Identifica ataques pesados para o sistema de dano do Player.
    /// Pode ser configurado no Inspector ou receber nomes em runtime.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyHeavyAttack : MonoBehaviour
    {
        [Header("Ataques Pesados")]
        [Tooltip("Nomes dos ataques fortes. Matching parcial e insensível a maiúsculas.")]
        [SerializeField] private string[] heavyAttackNames = new string[0];

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        private string _currentAttackName;
        private bool _currentIsHeavy;
        private bool _currentAttackAllowsClash = true;

        public string CurrentAttackName => _currentAttackName;
        public bool IsHeavyAttackActive => _currentIsHeavy;
        public bool IsClashAllowed => _currentAttackAllowsClash;

        /// <summary>Adiciona um nome sem apagar a configuração existente no Inspector.</summary>
        public void AddHeavyAttackName(string attackName)
        {
            if (string.IsNullOrWhiteSpace(attackName)) return;
            if (heavyAttackNames == null) heavyAttackNames = new string[0];

            for (int i = 0; i < heavyAttackNames.Length; i++)
                if (string.Equals(heavyAttackNames[i], attackName, StringComparison.OrdinalIgnoreCase))
                    return;

            Array.Resize(ref heavyAttackNames, heavyAttackNames.Length + 1);
            heavyAttackNames[heavyAttackNames.Length - 1] = attackName;
        }

        public void SetAttackName(string attackName, bool allowClash = true)
        {
            _currentAttackName = attackName;
            _currentIsHeavy = MatchesHeavyAttack(attackName);
            _currentAttackAllowsClash = allowClash;

            if (debugLogs)
                Debug.Log($"[{nameof(EnemyHeavyAttack)}] Ataque '{attackName}' iniciado. Heavy={_currentIsHeavy}.", this);
        }

        public void ClearAttackName()
        {
            _currentAttackName = null;
            _currentIsHeavy = false;
            _currentAttackAllowsClash = true;
        }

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