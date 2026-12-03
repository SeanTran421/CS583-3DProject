// Anything the player can look at and press E on implements this.
// Jordan's ritual objects, doors, hiding spots, pickups, etc.
public interface IInteractable
{
    
    // Text shown on screen while the player looks at this object.
    // Receives the player so it can change based on what they hold
    
    string GetPrompt(PlayerInteractor player);

    // Can the player use it right now? (hands free, has required item, not used up...)
    bool CanInteract(PlayerInteractor player);

    // Called when the player presses interact and CanInteract was true
    void Interact(PlayerInteractor player);
}