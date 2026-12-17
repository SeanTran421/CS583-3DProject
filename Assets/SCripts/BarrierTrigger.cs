using UnityEngine;


// Basically so that the player can't leave once stepping foot in the house
public class BarrierTrigger : MonoBehaviour
{

    [SerializeField] private GameObject barrier;

    private bool hasTriggered = false;

    private void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player") && !hasTriggered)
        {
            hasTriggered = true;

            barrier.SetActive(true);

            Debug.Log("Barrier activated, Player can't leave");
        }
    }


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
