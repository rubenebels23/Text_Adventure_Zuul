using System;

class Player
{
    // Fields / Properties
    public int Health { get; private set; }
    public Room CurrentRoom { get; set; }
    public Inventory Backpack { get; private set; }

    // Constructor
    public Player()
    {
        CurrentRoom = null;
        Health = 100;

        // 25 kg backpack
        Backpack = new Inventory(25);

        // Start item
        Item waterpistol = new Item(1, "waterpistol");
        Backpack.Put("waterpistol", waterpistol);
    }

 
    // Use an item from backpack
    public bool Use(string itemName, Enemy enemy)
    {
        if (string.IsNullOrWhiteSpace(itemName))
        {
            Console.WriteLine("Use what?");
            return false;
        }

        // Quick existence check (non-destructive)
        if (!Backpack.HasItem(itemName))
        {
            Console.WriteLine($"You dont have a {itemName} in your inventory.");
            return false;
        }

        // Decide behavior per item.
        switch (itemName)
        {
            //  Consumables (remove after use) 
            case "mousetail":
            {
                // Remove from backpack, then apply effect
                Item _ = Backpack.Get(itemName); // Get() removes it
                Console.WriteLine("You used the mousetail. It's a bit disgusting, but you feel a bit better.");
                Heal(1);
                break;
            }

            case "poopotion":
            {
                Item _ = Backpack.Get(itemName); // Get() removes it
                Console.WriteLine("'Ugh, this tastes like absolute shit. Oh wait...' You feel a little worse after drinking this.");
                Damage(5);
                break;
            }

            //  Reusable items (do NOT remove) 
            case "slingshot":
            {
                if (enemy != null && enemy.CurrentRoom == this.CurrentRoom)
                {
                    Console.WriteLine("You used the slingshot on the enemy!");
                    enemy.Damage(10);
                    if (!enemy.IsAlive())
                        Console.WriteLine("You defeated the enemy!");
                }
                else
                {
                    Console.WriteLine("You slingshotted in your own face.");
                }
                break;
            }

            case "waterpistol":
            {
                if (enemy != null && enemy.CurrentRoom == this.CurrentRoom)
                {
                    Console.WriteLine("You used the waterpistol on the enemy! It barely does anything!");
                    enemy.Damage(1);
                    if (!enemy.IsAlive())
                        Console.WriteLine("You defeated the enemy!");
                }
                else
                {
                    Console.WriteLine("You spray the waterpistol in your own face.");
                }
                break;
            }

            default:
                Console.WriteLine($"You can't use the {itemName}.");
                break;
        }

        return true;
    }


	// Take item from room chest

	public bool TakeFromChest(string itemName)
	{
		if (string.IsNullOrWhiteSpace(itemName))
		{
			Console.WriteLine("Take what?");
			return false;
		}

		// Retrieve (removes from chest)
		Item item = CurrentRoom.Chest.Get(itemName);

		if (item == null)
		{
			Console.WriteLine("There is no " + itemName + " in this room.");
			return false;
		}

		// Check capacity
		if (item.Weight > Backpack.FreeWeight())
		{
			Console.WriteLine("You cannot carry the " + itemName + " because it's too heavy.");
			// Put it back
			CurrentRoom.Chest.Put(itemName, item);
			return false;
		}

		// Add to backpack
		if (Backpack.Put(itemName, item))
		{
			Console.WriteLine("You have picked up the " + itemName + ".");
			return true;
		}

		// Fallback: return to chest
		CurrentRoom.Chest.Put(itemName, item);
		return false;
	}

    // Health helpers
	
    public int Damage(int amount)
    {
        Health -= amount;
        if (Health < 0) Health = 0;
        return Health;
    }

    public int Heal(int amount)
    {
        Health += amount;
        if (Health > 100) Health = 100;
        return Health;
    }

    public bool IsAlive() => Health > 0;
}
