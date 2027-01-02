using UnityEngine;

namespace MolimoByLulucaGameDev
{
    [DisallowMultipleComponent]
    public sealed class RecoverableLights : MonoBehaviour
    {
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField] private MolimoHealthContainer targetContainer;
        [SerializeField, Min(0.1f)] private float collectRadius = 1.25f;
        [SerializeField, Min(0.1f)] private float armDistance = 3f;

        private Vector3 _deathPosition;
        private bool _armed;
        private bool _collected;

        public void Configure(int charge, MolimoHealthContainer container, Vector3 deathPosition)
        {
            amount = Mathf.Max(1, charge);
            targetContainer = container;
            _deathPosition = deathPosition;
            _armed = false;
            _collected = false;
        }

        private void Update()
        {
            if (_collected) return;

            PlayerBrain brain = PlayerBrain.Instance;
            if (brain == null || !brain.IsAlive) return;

            if (!_armed)
            {
                if (Vector3.Distance(brain.transform.position, _deathPosition) >= armDistance)
                    _armed = true;
                return;
            }

            if (targetContainer == null) targetContainer = FindAnyObjectByType<MolimoHealthContainer>();
            if (targetContainer != null &&
                Vector3.Distance(brain.transform.position, transform.position) <= collectRadius)
                TryCollect();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected || !_armed) return;

            PlayerBrain brain = other.GetComponentInParent<PlayerBrain>();
            if (brain == null || !brain.IsAlive) return;
            if (Vector3.Distance(brain.transform.position, _deathPosition) < armDistance) return;

            TryCollect();
        }

        private void TryCollect()
        {
            if (_collected || targetContainer == null) return;

            int room = targetContainer.MaxHP - targetContainer.CurrentHP;
            if (room <= 0) return;

            int before = targetContainer.CurrentHP;
            if (!targetContainer.TryAddHP(Mathf.Min(amount, room))) return;

            amount -= targetContainer.CurrentHP - before;
            if (amount > 0) return;

            _collected = true;
            Destroy(gameObject);
        }
    }
}
