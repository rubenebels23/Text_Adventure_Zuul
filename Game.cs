using System;
using System.Diagnostics;

class Game
{
    // =========================
    // Fields & Properties
    // =========================

    private Parser commandParser;
    private Player player;

    // Simple gameplay state
    private bool vaultUnlocked = false;

    public Enemy Enemy { get; private set; }

    // Rooms we need to reference across methods
    private Room overflowChamber;
    private Room vaultRoom;
    private Room stairWellTop;

    // Timer for overflow damage
    private Stopwatch stopwatch;

    // =========================
    // Constructor
    // =========================
    public Game()
    {
        Enemy = new Enemy();
        commandParser = new Parser();
        player = new Player();
        stopwatch = new Stopwatch();

        CreateRooms();
    }

    // =========================
    // World Setup (rooms/items)
    // =========================
    private void CreateRooms()
    {
        // Rooms
        Room startRoom        = new Room("at the beginning of the sewers. With a brick wall behind you.");
        Room tunnel           = new Room("in a a tunnel. It's dark and there's liquid dropping from the ceiling.");
        Room utilityRoom      = new Room("in a utility room. There are some tools laying around.");
        Room abandonedSection = new Room("in an abandoned section of the sewers. It's packed full of dust and you can hear some strange noises.");
        Room storageRoom      = new Room("in a storage room. There are some boxes and barrels laying around.");
        Room staireWell1      = new Room("walking down the stairs but you are blocked by trash.");
        Room staireWell2      = new Room("walking up the stairs but you are blocked by trash. Maybe you can get rid of it by drilling a big hole in it.");
        Room restroom         = new Room("in a restroom. It smells awful, and the walls are covered in graffiti.");
        Room vault            = new Room("standing in front of a huge vault. You wonder what is inside.");
        Room overFlowRoom     = new Room("in the overflow chamber. The water is rising and you are drowning.(You're taking 5 damage per second)");

        // Keep handy references
        overflowChamber = overFlowRoom;
        vaultRoom       = vault;
        stairWellTop    = staireWell2;

        // Exits
        startRoom.AddExit("east",  tunnel);
        startRoom.AddExit("south", abandonedSection);
        startRoom.AddExit("west",  utilityRoom);
        startRoom.AddExit("down",  staireWell1);

        tunnel.AddExit("west", startRoom);
        tunnel.AddExit("east", overFlowRoom);
        overFlowRoom.AddExit("west", tunnel);

        utilityRoom.AddExit("east", startRoom);
        utilityRoom.AddExit("north", restroom);
        restroom.AddExit("south", utilityRoom);

        abandonedSection.AddExit("north", startRoom);
        abandonedSection.AddExit("east",  storageRoom);
        abandonedSection.AddExit("west",  vault);
        vault.AddExit("east", abandonedSection);

        storageRoom.AddExit("west", abandonedSection);
        storageRoom.AddExit("up",   staireWell2);

        staireWell1.AddExit("up",   startRoom);
        staireWell2.AddExit("down", storageRoom);

        // Items
        Item mousetail = new Item(3, "Why would you even want to pick up a mousetail? You still picked it up tho.");
        Item poopotion = new Item(5, "You picked up a bottle which looks like all the colors combined... You are wondering if u should drink it.");
        Item slingshot = new Item(2, "You picked up a slingshot. You can use it to shoot things.");
        Item drill     = new Item(4, "Wow! this looks good. I wonder what I can do with this.");
        Item key       = new Item(1, "KEYYYYYY!!!!");

        abandonedSection.Chest.Put("mousetail",  mousetail);
        storageRoom.Chest.Put("poopotion",       poopotion);
        utilityRoom.Chest.Put("slingshot",       slingshot);
        vault.Chest.Put("drill",                 drill);
        restroom.Chest.Put("key",                key);

        // Start positions
        player.CurrentRoom = startRoom;
        Enemy.CurrentRoom  = storageRoom;
    }

    // =========================
    // Game Loop
    // =========================
    public void Play()
    {
        PrintWelcome();

        bool finished = false;
        while (!finished)
        {
            stopwatch.Start();

            Command command = commandParser.GetCommand();

            // Only applies damage if you are in the overflow chamber
            ApplyOverflowDamage();

            finished = ProcessCommand(command);

            if (!player.IsAlive())
            {
                finished = true;
                Console.WriteLine("You died, noob!");
            }

            stopwatch.Reset();
        }

        Console.WriteLine("Thank you for playing.");
        Console.WriteLine("Press [Enter] to continue.");
        Console.ReadLine();
    }

    // =========================
    // Command Dispatch
    // =========================
    private bool ProcessCommand(Command command)
    {
        bool wantToQuit = false;

        if (command.IsUnknown())
        {
            Console.WriteLine("I don't know what you mean...");
            return wantToQuit;
        }

        switch (command.CommandWord)
        {
            case "help":
                PrintHelp();
                break;

            case "go":
                GoRoom(command);
                break;

            case "quit":
                wantToQuit = true;
                break;

            case "look":
                PrintLook();
                break;

            case "status":
                PrintStatus();
                break;

            case "take":
                Take(command);
                break;

            case "drop":
                Drop(command);
                break;

            case "use":
                PrintUse(command);
                break;


        }

        return wantToQuit;
    }

    // =========================
    // Commands
    // =========================

    private void PrintWelcome()
    {
        Console.WriteLine();
        Console.WriteLine("Welcome to 'The Sewers' ");
        Console.WriteLine("You fell into the sewers while working your regular 9-5. You feel scared so you take your water pistol out of your suitcase");
        Console.WriteLine("U smell a really nasty air hanging around this place, and you don’t feel comfortable at all… ");
        Console.WriteLine("Type 'help' if you need help.");
        Console.WriteLine();
        Console.WriteLine(player.CurrentRoom.GetLongDescription());
    }

    private void PrintHelp()
    {
        Console.WriteLine("You are lost. You are alone.");
        Console.WriteLine("You wander around in the sewers besides the stinky water.");
        Console.WriteLine();
        commandParser.PrintValidCommands();
    }

    private void PrintStatus()
    {
        Console.WriteLine("Your Health is: " + player.Health);
        Console.WriteLine("Your suitcase contains: " + player.Backpack.ShowInventory());
        Console.WriteLine("You are carrying: " + player.Backpack.TotalWeight() + "kg. You have " + player.Backpack.FreeWeight() + "kg free space.");
    }

    private void PrintUse(Command command)
    {
        if (!command.HasSecondWord())
        {
            Console.WriteLine("Use what?");
            return;
        }

        string itemName = command.SecondWord;
        string target   = command.HasThirdWord() ? command.ThirdWord : null;

        // Intercept vault unlock: "use key vault"
        if (itemName != null && itemName.ToLowerInvariant() == "key" &&
            target   != null && target.ToLowerInvariant()   == "vault")
        {
            HandleVaultUse(command);
            return; // do not fall through to generic item usage
        }

        // Generic item use (weapons etc.)
        player.Use(itemName, Enemy);

        // Drill escape: "use drill up"
        if (itemName == "drill" && target == "up")
        {
            if (!player.Backpack.HasItem(itemName))
            {
                Console.WriteLine("You don't have a drill in your inventory.");
                return;
            }
            else if (player.CurrentRoom == stairWellTop)
            {
                Console.WriteLine("As you drill ur way through the piles of trash. You can finally see your beloved 9-5 life again!");
                Console.WriteLine("Congratulations! Back to working for a boss until you're 70 years old.");
                Console.WriteLine("Press [Enter] to continue.");
                Environment.Exit(0);
            }
            else
            {
                Console.WriteLine("Doesn't seem to work here.");
            }
        }
    }

 
    private void PrintLook()
    {
        // Locked vault: don't reveal contents
        if (player.CurrentRoom == vaultRoom && !vaultUnlocked)
        {
            Console.WriteLine(player.CurrentRoom.GetLongDescription());
            Console.WriteLine("The vault is locked. You need to unlock it with a key. Try: use key vault");
            return;
        }
		// Normal room description
		Console.WriteLine(player.CurrentRoom.GetLongDescription());
		Console.WriteLine("Items in the room: " + player.CurrentRoom.Chest.ShowInventory());

        // Enemy info
		if (Enemy != null && Enemy.CurrentRoom == player.CurrentRoom && Enemy.IsAlive())
		{
			Console.WriteLine($"There is an {Enemy} standing in front of you. It has {Enemy.Health} health! Use your weapon to kill it");
		}
		else if (Enemy != null && Enemy.CurrentRoom == player.CurrentRoom && !Enemy.IsAlive())
		{
			Console.WriteLine($"There is a smelly dead {Enemy} lying here.");
		}
		else
		{
			Console.WriteLine("Enemies in the room: None");
		}
    }

    private void GoRoom(Command command)
    {
        if (!command.HasSecondWord())
        {
            Console.WriteLine("Go where?");
            return;
        }

        string direction = command.SecondWord;

        Room nextRoom = player.CurrentRoom.GetExit(direction);
        if (nextRoom == null)
        {
            Console.WriteLine("There is no door to " + direction + "!");
            return;
        }

        player.Damage(1);
        player.CurrentRoom = nextRoom;

        Console.WriteLine(player.CurrentRoom.GetLongDescription());
    }

    private void Take(Command command)
    {
        // Prevent looting vault before it is unlocked
        if (player.CurrentRoom == vaultRoom && !vaultUnlocked)
        {
            Console.WriteLine("The vault is locked.");
            return;
        }

        if (!command.HasSecondWord())
        {
            Console.WriteLine("Take what?");
            return;
        }

        string itemName = command.SecondWord;

        if (!player.TakeFromChest(itemName))
        {
            return;
        }

        // Flavor messages
        switch (itemName)
        {
            case "mousetail":
                Console.WriteLine("Why would you even want to pick up a mousetail? You still picked it up tho.");
                break;
            case "poopotion":
                Console.WriteLine("You picked up a bottle which looks like all the colors combined... You are wondering if you should drink it.");
                break;
            case "slingshot":
                Console.WriteLine("Dayum! I finally don't have to rely on my stupid water pistol anymore.");
                break;
            case "key":
                Console.WriteLine("Did you really shove your whole arm in that stinky toilet?");
                break;
            case "drill":
                Console.WriteLine("Wow! This looks good. I wonder what I can do with this.");
                break;
        }
    }

    private void Drop(Command command)
    {
        if (!command.HasSecondWord())
        {
            Console.WriteLine("Drop what?");
            return;
        }

        string itemName = command.SecondWord;

        Item item = player.Backpack.Get(itemName);
        if (item != null)
        {
            player.CurrentRoom.Chest.Put(itemName, item);
            Console.WriteLine($"You dropped the {itemName}.");
        }
        else
        {
            Console.WriteLine($"You don't have a {itemName} to drop.");
        }
    }

    

    // Apply damage for time spent while inside the overflow chamber
    private void ApplyOverflowDamage()
    {
        if (player.CurrentRoom == overflowChamber)
        {
            stopwatch.Stop();
            int seconds = stopwatch.Elapsed.Seconds;

            for (int i = 0; i < seconds; i++)
            {
                player.Damage(5);
            }

            Console.WriteLine("You're struggling in the flooded chamber!");

            if (!player.IsAlive() && player.CurrentRoom == overflowChamber)
            {
                Console.WriteLine("You drowned in the overflow chamber!");
            }
        }
    }

    // Handles: "use key vault"
    private void HandleVaultUse(Command command)
    {
        if (player.CurrentRoom != vaultRoom)
        {
            Console.WriteLine("You are not near the vault door.");
            return;
        }

        if (!command.HasSecondWord() || !command.HasThirdWord())
        {
            Console.WriteLine("Use what on what? Try: use key vault");
            return;
        }

        string item   = command.SecondWord.ToLowerInvariant();
        string target = command.ThirdWord.ToLowerInvariant();

        if (item != "key" || target != "vault")
        {
            Console.WriteLine("That doesn't seem to work. Try: use key vault");
            return;
        }

        if (!player.Backpack.HasItem("key"))
        {
            Console.WriteLine("You don't have a key.");
            return;
        }

        if (vaultUnlocked)
        {
            Console.WriteLine("The vault is already unlocked.");
            return;
        }

        vaultUnlocked = true;
        Console.WriteLine("You insert the key and unlock the vault door. It clicks open.");
    }
}
