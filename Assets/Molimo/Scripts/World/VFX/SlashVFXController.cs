using System;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Configuração de UM corte estilizado (Simple Stylized Slash Pack 2).
    /// Cada entrada corresponde a um swing/golpe distinto do personagem.
    /// </summary>
    [Serializable]
    public class SlashSetup
    {
        [Tooltip("Nome do golpe para identificar no Inspector. Ex.: Attack1_Diagonal.")]
        public string nomeDoGolpe;        // Ex: "Attack1_Diagonal"
        [Tooltip("Prefab do corte (Simple Stylized Slash Pack 2).")]
        public GameObject slashPrefab;    // Prefab do Simple Stylized Slash Pack 2
        [Tooltip("Rotação local do corte. Ex.: (0, 0, -45) para diagonal.")]
        public Vector3 rotacaoLocal;      // Ex: (0, 0, -45) para diagonal
        [Tooltip("Ajuste fino de posição relativamente ao SlashCenter (frente/lado).")]
        public Vector3 offsetPosicao;     // Ajuste fino para frente/lado se precisar
        [Tooltip("ON: o corte acompanha o movimento do personagem (parentado a ele).")]
        public bool seguirPersonagem = true;
        [Tooltip("ON: espelha o corte no eixo X local (flip horizontal) \u2014 para golpes que v\u00e3o do lado oposto, sem criares um segundo prefab.")]
        public bool flip = false;
    }

    /// <summary>
    /// Controlador GENÉRICO de cortes estilizados da espada — serve para qualquer
    /// personagem com espada (Zakar, Kim, clones...). Requer um Empty "SlashCenter"
    /// na raiz do personagem, à altura do peito/ombro (Y ≈ 1.1-1.2, Z ≈ 0.3-0.5
    /// à frente): o corte nasce sempre em torno desse eixo, alinhado com a
    /// direção para onde o personagem olha.
    /// Chamado por Animation Event (SpawnSlash com o índice do golpe) ou por
    /// ponte (ex.: ZakarWeaponHitBox.SpawnSlashByIndex via ZakarAnimationEventRelay).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Molimo/VFX/Slash VFX Controller")]
    public class SlashVFXController : MonoBehaviour
    {
        [Tooltip("Empty SlashCenter (peito/ombro do personagem, um pouco à frente). Vazio = usa o próprio transform.")]
        public Transform slashCenter;     // Arraste o objeto SlashCenter aqui
        [Tooltip("Configure cada ataque no Inspector (um por swing).")]
        public SlashSetup[] golpes;       // Configure cada ataque no Inspector
        [Tooltip("Tempo de vida do corte quando o prefab NÃO tem VFXAutoDestroy (self-destruct).")]
        [Min(0.05f)]
        public float tempoDeVida = 1.2f;
        [Tooltip("ON: a velocidade do corte acompanha o Speed do Animator do personagem — estados de ataque mais lentos/rápidos e slow-mo desaceleram/aceleram o corte também. O Tempo De Vida ajusta-se em consequência.")]
        public bool velocidadeDaAnimacao = true;

        private Animator cachedAnimator;

        /// <summary>Animation Event: spawna o corte do golpe 'index' (ordem do array Golpes).
        /// O Flip usado é o do setup no Inspector.</summary>
        public void SpawnSlash(int index)
        {
            SpawnSlashInternal(index, null);
        }

        /// <summary>Animation Event: igual ao SpawnSlash mas FORÇA o Flip ON —
        /// usa esta variante no evento quando o swing desse clip precisa do corte
        /// espelhado, sem mudar o checkbox no Inspector (o Unity só aceita UM
        /// parâmetro por evento, por isso o flip vem pela função escolhida).</summary>
        public void SpawnSlashFlipped(int index)
        {
            SpawnSlashInternal(index, true);
        }

        private void SpawnSlashInternal(int index, bool? flipOverride)
        {
            if (index < 0 || golpes == null || index >= golpes.Length) return;

            SlashSetup setup = golpes[index];
            if (setup == null || setup.slashPrefab == null) return;

            Transform center = slashCenter != null ? slashCenter : transform;
            Vector3 pos = center.TransformPoint(setup.offsetPosicao);
            Quaternion rot = center.rotation * Quaternion.Euler(setup.rotacaoLocal);

            GameObject slash = Instantiate(setup.slashPrefab, pos, rot);

            // Velocidade do corte = velocidade da ANIMAÇÃO do personagem:
            // multiplica a simulation speed dos ParticleSystems e o speed de
            // Animator/Animation do próprio corte pelo speed atual do Animator.
            float animSpeed = 1f;
            if (velocidadeDaAnimacao)
            {
                if (cachedAnimator == null) cachedAnimator = GetComponentInParent<Animator>();
                if (cachedAnimator != null) animSpeed = Mathf.Max(0.01f, cachedAnimator.speed);
            }
            if (!Mathf.Approximately(animSpeed, 1f))
                ApplySlashSpeed(slash, animSpeed);

            // Flip horizontal: espelha o corte no eixo X LOCAL do prefab
            // (preserva a escala original do prefab, apenas inverte o sinal do X).
            // O evento pode forçar o flip (SpawnSlashFlipped) ou usar o do Inspector.
            bool flip = flipOverride ?? setup.flip;
            if (flip)
            {
                Vector3 scale = slash.transform.localScale;
                scale.x = -scale.x;
                slash.transform.localScale = scale;
            }

            // Faz o efeito acompanhar o movimento/dash do personagem.
            if (setup.seguirPersonagem)
                slash.transform.SetParent(transform, true);

            // Prefabs com VFXAutoDestroy tratam do próprio ciclo de vida
            // (padrão do projeto); os outros autodestroem após Tempo De Vida —
            // esticado/encolhido pela velocidade da animação (corte lento vive mais).
            if (slash.GetComponent<VFXAutoDestroy>() == null)
                Destroy(slash, tempoDeVida / animSpeed);
        }

        /// <summary>Escala a velocidade de reprodução do corte pelo fator dado
        /// (ParticleSystems, Animator e Animation do prefab).</summary>
        private static void ApplySlashSpeed(GameObject slash, float speed)
        {
            ParticleSystem[] systems = slash.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] == null) continue;
                ParticleSystem.MainModule main = systems[i].main;
                main.simulationSpeed = main.simulationSpeed * speed;
            }

            Animator slashAnimator = slash.GetComponent<Animator>();
            if (slashAnimator != null) slashAnimator.speed *= speed;

            Animation slashAnimation = slash.GetComponent<Animation>();
            if (slashAnimation != null)
            {
                foreach (AnimationState state in slashAnimation)
                    state.speed *= speed;
            }
        }
    }
}
