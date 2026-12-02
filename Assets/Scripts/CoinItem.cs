using UnityEngine;

public class CoinItem : MonoBehaviour
{
    private bool collected = false;

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        if (other.CompareTag("Player"))
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                collected = true;
                // Identificador único de esta instancia de moneda
                string uniqueCoinId = "Moneda_" + gameObject.GetInstanceID();
                player.AddCoin(uniqueCoinId);

                Destroy(gameObject);
            }
        }
    }
}