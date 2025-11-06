using System;
using Mandatory2DGameFramework.Logger;
using Mandatory2DGameFramework.worlds;
using Mandatory2DGameFramework.Factory;
using Mandatory2DGameFramework.model.attack;
using Mandatory2DGameFramework.model.defence;
using Mandatory2DGameFramework.Strategy;
using Mandatory2DGameFramework.model.Cretures;

namespace Mandatory2DGameFramework.Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // Start logging to console for the demo
            MyLogger.Instance.SetDebugLogging();
            MyLogger.Instance.LogInfo("Demo starting...");

            // Create world (loads GameConfig.xml via GameConfigLoader)
            var world = new World();
            Console.WriteLine($"World created: {world}");
            MyLogger.Instance.LogInfo($"World created: {world}");

            // Create items via factory
            var swordObj = WorldObjectFactory.CreateObject("sword", "Excalibur", 8) as AttackItem;
            var bowObj = WorldObjectFactory.CreateObject("axe", "BattleAxe", 6) as AttackItem;
            var shieldObj = WorldObjectFactory.CreateObject("shield", "Wooden Shield", 2) as DefenceItem;

            // Create two demo creatures (concrete subclasses of the framework's Creature)
            var attacker = new DemoCreature("Attacker", 30);
            var defender = new DemoCreature("Defender", 20);

            // Attach strategies and equipment
            if (swordObj != null)
            {
                attacker.AttackStrategy = new MeleeAttackStrategy(swordObj);
                MyLogger.Instance.LogInfo($"{attacker.Name} equipped with {swordObj.Name} (Hit={swordObj.Hit})");
            }

            // Create a basic defence strategy from the DefenceItem
            IDefenceStrategy defStrategy = new SimpleDefenceStrategy(shieldObj);
            MyLogger.Instance.LogInfo($"{defender.Name} has base defence value {defStrategy.GetDefenceValue()}");

            // Demonstrate Composite: defender also wears an extra shield (composite)
            var composite = new DefenceComposite();
            composite.AddDefence(defStrategy);
            // Add a small passive defence as another component
            composite.AddDefence(new SimpleDefenceStrategy(new DefenceItem { Name = "Boots", ReduceHitPoint = 1 }));
            defender.DefenceStrategy = composite;

            // Subscribe to Observer event
            defender.CreatureWasHit += (s, e) =>
            {
                Console.WriteLine($"Event: {e.CreatureName} was hit for {e.DamageTaken}. Current HP: {e.CurrentHitPoints}");
                MyLogger.Instance.LogInfo($"Event: {e.CreatureName} was hit for {e.DamageTaken}. Current HP: {e.CurrentHitPoints}");
            };

            // Show initial HP
            Console.WriteLine($"{attacker.Name} HP: {attacker.HitPoint}");
            Console.WriteLine($"{defender.Name} HP: {defender.HitPoint}");

            // Attack sequence
            int damage = attacker.Hit();                  // Template method -> returns damage
            Console.WriteLine($"{attacker.Name} deals {damage} raw damage.");
            defender.ReceiveHit(damage);                  // Defender applies defence

            defender = (DemoCreature)(defender + 5);
            Console.WriteLine($"{defender.Name} healed. HP: {defender.HitPoint}");

            // Demonstrate Decorator: boost defence temporarily
            defender.DefenceStrategy = new BoostDefenceDecorator(defender.DefenceStrategy!, 2);
            Console.WriteLine($"Applied boost decorator to {defender.Name}'s defence (boost +2).");

            // Attack again
            damage = attacker.Hit();
            Console.WriteLine($"{attacker.Name} deals {damage} raw damage (2).");
            defender.ReceiveHit(damage);

            // Final state
            Console.WriteLine($"Final HP - {attacker.Name}: {attacker.HitPoint}, {defender.Name}: {defender.HitPoint}");

            MyLogger.Instance.LogInfo("Demo finished.");
            MyLogger.Instance.RemoveDebugLogging();
        }

        // --- Demo helper classes (simple concrete implementations used only in the demo) ---

        // Concrete creature implementing the template primitives from the framework's Creature
        private class DemoCreature : Creature
        {
            public DemoCreature(string name, int hp)
            {
                Name = name;
                HitPoint = hp;
            }

            protected override int CalculateBaseDamage()
            {
                // baseline strength
                return 1;
            }

            protected override int ApplyAttackBonus(int baseDamage)
            {
                // Use attack strategy if present
                int bonus = 0;
                if (AttackStrategy != null)
                {
                    bonus = AttackStrategy.CalculateDamageBonus();
                }
                return baseDamage + bonus;
            }
        }

        // Simple defence strategy that uses a DefenceItem
        private class SimpleDefenceStrategy : IDefenceStrategy
        {
            private readonly DefenceItem? _item;

            public SimpleDefenceStrategy(DefenceItem? item)
            {
                _item = item;
            }

            public int ReduceDamage(int incomingDamage)
            {
                int reduce = _item?.ReduceHitPoint ?? 0;
                int remaining = Math.Max(0, incomingDamage - reduce);
                return remaining;
            }

            public int GetDefenceValue()
            {
                return _item?.ReduceHitPoint ?? 0;
            }
        }

        // Decorator that increases defence value (wraps an existing IDefenceStrategy)
        private class BoostDefenceDecorator : DefenceDecorator
        {
            private readonly int _boost;

            public BoostDefenceDecorator(IDefenceStrategy defence, int boost)
                : base(defence)
            {
                _boost = boost;
            }

            public override int ReduceDamage(int incomingDamage)
            {
                // increase the effective defence value by _boost
                int originalRemaining = _wrappee.ReduceDamage(incomingDamage);
                // compute what the wrapped defence would have reduced, then boost that reduction
                int boostedRemaining = Math.Max(0, originalRemaining - _boost);
                return boostedRemaining;
            }

            public override int GetDefenceValue()
            {
                return _wrappee.GetDefenceValue() + _boost;
            }
        }
    }
}