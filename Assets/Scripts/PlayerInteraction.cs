using UnityEngine;

/// <summary>
/// Handles contextual interaction (E / Space) with the counter and tables.
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] private GameObject coffeeVisual;

    private bool _hasCoffee;
    private bool _nearCounter;
    private TableOrder _nearbyTable;

    private void Start()
    {
        SetCoffeeVisual(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space))
        {
            Interact();
        }
    }

    private void Interact()
    {
        if (_nearCounter && !_hasCoffee)
        {
            _hasCoffee = true;
            SetCoffeeVisual(true);
            Debug.Log("[Player] Picked up coffee.");
            return;
        }

        if (_nearbyTable != null && _hasCoffee)
        {
            if (_nearbyTable.TryDeliver())
            {
                _hasCoffee = false;
                SetCoffeeVisual(false);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Counter"))
        {
            _nearCounter = true;
        }
        else if (other.TryGetComponent(out TableOrder table))
        {
            _nearbyTable = table;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Counter"))
        {
            _nearCounter = false;
        }
        else if (other.TryGetComponent(out TableOrder table) && _nearbyTable == table)
        {
            _nearbyTable = null;
        }
    }

    private void SetCoffeeVisual(bool active)
    {
        if (coffeeVisual != null)
        {
            coffeeVisual.SetActive(active);
        }
    }
}
