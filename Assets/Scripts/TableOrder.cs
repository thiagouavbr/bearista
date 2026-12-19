using System;
using Bearista.Art;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages a table's coffee order lifecycle, patience timer, and delivery.
/// </summary>
public class TableOrder : MonoBehaviour
{
    public static event Action<int> OnOrderDelivered;

    public enum OrderState
    {
        WaitingForOrder,
        ActiveOrder,
        Served
    }

    [Header("Order Settings")]
    [SerializeField] private float maxPatienceTime = 20f;
    [SerializeField] private float nextOrderDelay = 3f;
    [SerializeField] private int pointsPerDelivery = 10;

    [Header("3D Art Integration")]
    [SerializeField] private BearMoodController bearMood;
    [SerializeField] private Transform mugSpot;

    [Header("Visuals (Optional for Greyboxing)")]
    [SerializeField] private GameObject orderBubbleVisual;
    [SerializeField] private Image patienceBar;

    public Transform MugSpot => mugSpot;

    public OrderState CurrentState { get; private set; } = OrderState.WaitingForOrder;
    public float PatienceNormalized => maxPatienceTime > 0f ? Mathf.Clamp01(_currentPatience / maxPatienceTime) : 0f;

    private float _currentPatience;
    private float _delayTimer;

    private void Start()
    {
        StartNewOrder();
    }

    private void Update()
    {
        switch (CurrentState)
        {
            case OrderState.ActiveOrder:
                _currentPatience -= Time.deltaTime;
                UpdatePatienceBar();
                if (_currentPatience <= 0f)
                {
                    ExpireOrder();
                }
                break;

            case OrderState.WaitingForOrder:
            case OrderState.Served:
                _delayTimer -= Time.deltaTime;
                if (_delayTimer <= 0f)
                {
                    StartNewOrder();
                }
                break;
        }
    }

    /// <summary>
    /// Attempts to deliver coffee to this table. Returns true if the order was active.
    /// </summary>
    public bool TryDeliver()
    {
        if (CurrentState != OrderState.ActiveOrder)
        {
            return false;
        }

        CurrentState = OrderState.Served;
        _delayTimer = nextOrderDelay;
        SetBubbleActive(false);

        Debug.Log($"[{name}] Order delivered! +{pointsPerDelivery} points.");
        if (bearMood != null)
        {
            bearMood.SetMood(BearMood.Happy);
        }
        OnOrderDelivered?.Invoke(pointsPerDelivery);
        return true;
    }

    private void StartNewOrder()
    {
        CurrentState = OrderState.ActiveOrder;
        _currentPatience = maxPatienceTime;
        SetBubbleActive(true);
    }

    private void ExpireOrder()
    {
        CurrentState = OrderState.WaitingForOrder;
        _delayTimer = nextOrderDelay;
        SetBubbleActive(false);
        Debug.Log($"[{name}] Order expired! No points awarded.");
    }

    private void SetBubbleActive(bool active)
    {
        if (orderBubbleVisual != null)
        {
            orderBubbleVisual.SetActive(active);
        }

        if (patienceBar != null)
        {
            patienceBar.gameObject.SetActive(active);
        }
    }

    private void UpdatePatienceBar()
    {
        if (bearMood != null)
        {
            bearMood.SetPatienceNormalized(PatienceNormalized);
        }

        if (patienceBar == null)
        {
            return;
        }

        float ratio = PatienceNormalized;
        patienceBar.fillAmount = ratio;

        if (ratio > 0.6f)
        {
            patienceBar.color = Color.green;
        }
        else if (ratio >= 0.3f)
        {
            patienceBar.color = Color.yellow;
        }
        else
        {
            patienceBar.color = Color.red;
        }
    }
}
