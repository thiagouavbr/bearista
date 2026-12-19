using Bearista.Art;
using UnityEngine;

/// <summary>
/// Handles contextual interaction (E / Space) with the counter and tables.
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    [Header("3D Art Integration")]
    [SerializeField] private OtterAnimatorBridge otterBridge;
    [SerializeField] private GameObject coffeeMugPrefab;

    [Header("Greyboxing Fallback")]
    [SerializeField] private GameObject coffeeVisual;

    private bool _hasCoffee;
    private bool _nearCounter;
    private TableOrder _nearbyTable;

    private void Start()
    {
        if (otterBridge == null)
        {
            otterBridge = GetComponentInChildren<OtterAnimatorBridge>();
        }

        SetCoffeeVisual(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space))
        {
            Interact();
        }
    }

    /// <summary>
    /// Public entry point for the mobile UI interact button.
    /// </summary>
    public void OnInteractButtonPressed()
    {
        Interact();
    }

    private void Interact()
    {
        if (_nearCounter && !_hasCoffee)
        {
            _hasCoffee = true;

            if (otterBridge != null && coffeeMugPrefab != null)
            {
                GameObject mug = Instantiate(coffeeMugPrefab);
                otterBridge.AttachDrink(mug);
            }
            else
            {
                SetCoffeeVisual(true);
            }

            Debug.Log("[Player] Picked up coffee.");
            return;
        }

        if (_nearbyTable != null && _hasCoffee)
        {
            if (_nearbyTable.TryDeliver())
            {
                _hasCoffee = false;

                if (otterBridge != null)
                {
                    GameObject mug = otterBridge.DetachDrink(destroyObject: false);
                    if (mug != null)
                    {
                        if (_nearbyTable.MugSpot != null)
                        {
                            mug.transform.SetParent(_nearbyTable.MugSpot, false);
                            mug.transform.localPosition = Vector3.zero;
                            mug.transform.localRotation = Quaternion.identity;
                        }
                        else
                        {
                            Destroy(mug);
                        }
                    }
                }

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
