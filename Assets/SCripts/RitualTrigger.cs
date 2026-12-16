using UnityEngine;

public class RitualTrigger : MonoBehaviour
{

    [SerializeField] private EventManager eventManager;

    private void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player"))
        {
            eventManager.CompleteRitual();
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
