using System;
using System.Collections.Generic;
using Mandatory2DGameFramework.Config;         // For IGameConfigLoader
using Mandatory2DGameFramework.Configuration; // For GameConfigLoader
using Mandatory2DGameFramework.Decorator;     // For BoostDefenceDecorator
using Mandatory2DGameFramework.Factory;
using Mandatory2DGameFramework.Logger;
using Mandatory2DGameFramework.model;         // For IAttackable
using Mandatory2DGameFramework.model.attack;
using Mandatory2DGameFramework.model.Cretures;
using Mandatory2DGameFramework.model.defence;
using Mandatory2DGameFramework.Strategy;
using Mandatory2DGameFramework.worlds;

namespace Mandatory2DGameFramework.Demo
{
    internal class Program
    {
        // En "Battle Reporter", der demonstrerer Observer Pattern
        // Denne metode kan abonnere på ethvert Creature's 'CreatureWasHit'-event.
        private static void BattleReporter(object? sender, CreatureHitEventArgs e)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[BATTLE-LOG] {e.CreatureName} blev ramt for {e.DamageTaken}! HP er nu: {e.CurrentHitPoints}");
            Console.ResetColor();

            if (e.CurrentHitPoints <= 0)
            {
                Console.WriteLine($"[BATTLE-LOG] {e.CreatureName} er besejret!");
            }
        }

        static void Main(string[] args)
        {
            // --- KAPITEL 0: OPSÆTNING ---
            // Starter Logger og indlæser Verden (via Dependency Injection)
            MyLogger.Instance.SetDebugLogging();
            MyLogger.Instance.LogInfo("Demoen 'Heltens Prøvelse' starter...");

            IGameConfigLoader loader = new GameConfigLoader();
            IWorld world = new World(loader);
            Console.WriteLine($"Verdenen '{world.CurrentGameLevel}' er skabt (Størrelse: {world.MaxX}x{world.MaxY})");
            Console.WriteLine("---");

            // Vi bruger Factory til at skabe alle de genstande, vi skal bruge i vores historie
            var rustySword = WorldObjectFactory.CreateObject("sword", "Rustent Sværd", 4);
            var orcShield = WorldObjectFactory.CreateObject("shield", "Ork Skjold", 2);
            var ironShield = WorldObjectFactory.CreateObject("shield", "Jernskjold", 4);

            // --- KAPITEL 1: HELTEN OG UHYRET ---
            // Vi opretter vores karakterer. De er konkrete klasser, der arver fra Creature.
            Creature conan = new Warrior("Krigeren Conan");
            Creature grom = new Orc("Orken Grom");
            IAttackable barricade = new Barricade("Træ-barrikade", 20); // Vores IAttackable

            // Vi sætter vores Observer (BattleReporter) til at lytte på BÅDE Conan og Grom
            conan.CreatureWasHit += BattleReporter;
            grom.CreatureWasHit += BattleReporter;

            // Karaktererne "Looter" deres start-udstyr (demonstrerer Loot() + Strategy)
            conan.Loot(rustySword!);
            grom.Loot(orcShield!);

            Console.WriteLine($"{conan.Name} (HP: {conan.HitPoint}) er klar til kamp.");
            Console.WriteLine($"{grom.Name} (HP: {grom.HitPoint}) brøler og er klar.");
            Console.WriteLine("---");


            // --- KAPITEL 2: BARRIKADEN ---
            // Conan skal først bryde igennem en forhindring.
            // Beviser at vi kan angribe et IAttackable-objekt, der IKKE er en Creature.
            MyLogger.Instance.LogInfo($"{conan.Name} angriber {barricade.Name}!");
            int barricadeDamage = conan.Hit(); // Template Method
            barricade.ReceiveHit(barricadeDamage);
            Console.WriteLine($"{conan.Name} slår barrikaden for {barricadeDamage} skade. Barrikade HP: {barricade.HitPoint}");
            Console.WriteLine("---");

            // --- KAPITEL 3: DUELEN BEGYNDER ---
            // Conan angriber Grom.
            MyLogger.Instance.LogInfo($"{conan.Name} angriber {grom.Name}!");
            int conanDamage = conan.Hit(); // Template Method + Strategy
            grom.ReceiveHit(conanDamage);  // Observer + Composite (Grom har ét skjold)
            Console.WriteLine("---");

            // --- KAPITEL 4: GROM SLÅR IGEN ---
            // Nu angriber Grom.
            MyLogger.Instance.LogInfo($"{grom.Name} angriber {conan.Name}!");
            int gromDamage = grom.Hit();
            conan.ReceiveHit(gromDamage); // Conan har intet forsvar endnu!
            Console.WriteLine("---");

            // Conan finder et Jernskjold! (Demonstrerer Loot() + Composite)
            MyLogger.Instance.LogInfo($"{conan.Name} finder et {ironShield!.Name}!");
            conan.Loot(ironShield); // Conan har intet forsvar, så dette bliver hans nye DefenceStrategy
            Console.WriteLine("---");

            // --- KAPITEL 5: ET MAGISK ØJEBLIK ---
            // Conan bruger en magisk helbredelse (Demonstrerer Operator Overload)
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"En guddommelig kraft helbreder {conan.Name}!");
            conan += 20; // Operator Overload '+'
            Console.ResetColor();
            Console.WriteLine("---");

            // Grom bliver rasende og indtager en "Defensive Stance" (Demonstrerer Decorator)
            // Vi antager, at du har en "BoostDefenceDecorator" i din Decorator-mappe
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"{grom.Name} indtager en defensiv position!");
            grom.DefenceStrategy = new MagicResistDecorator(grom.DefenceStrategy!, 5); // +5 i forsvar OVENPÅ skjoldet
            Console.ResetColor();
            Console.WriteLine("---");

            // --- KAPITEL 6: DET ENDELIGE SLAG ---
            MyLogger.Instance.LogInfo($"{conan.Name} angriber {grom.Name} igen!");
            conanDamage = conan.Hit();
            // Grom modtager nu skade, som beregnes af BÅDE hans Composite (skjold) OG hans Decorator (Defensive Stance)
            grom.ReceiveHit(conanDamage);
            Console.WriteLine("---");

            // Final state
            Console.WriteLine("--- KAMPEN ER SLUT ---");
            Console.WriteLine($"Final HP - {conan.Name}: {conan.HitPoint}");
            Console.WriteLine($"Final HP - {grom.Name}: {grom.HitPoint}");
            Console.WriteLine($"Final HP - {barricade.Name}: {barricade.HitPoint}");

            MyLogger.Instance.LogInfo("Demoen er færdig.");
            MyLogger.Instance.RemoveDebugLogging();
        }

        // --- Heltens og Uhyrets "Klasse-skabeloner" ---

        /// <summary>
        /// Konkret Creature: En kriger.
        /// Implementerer Template Method-trinene fra Creature.
        /// </summary>
        private class Warrior : Creature
        {
            public Warrior(string name)
            {
                Name = name;
                HitPoint = 120; // Warriors er stærke
            }

            protected override int CalculateBaseDamage()
            {
                // Warriors er stærke. Deres base-skade (uden våben) er 2.
                return 2;
            }

            protected override int ApplyAttackBonus(int baseDamage)
            {
                int bonus = 0;
                if (AttackStrategy != null)
                {
                    bonus = AttackStrategy.CalculateDamageBonus();
                }

                // En Warrior's "Rage": Slår 10% hårdere, hvis den er under 30 HP
                if (HitPoint < 30)
                {
                    bonus = (int)(bonus * 1.10);
                }

                return baseDamage + bonus;
            }
        }

        /// <summary>
        /// Konkret Creature: En ork.
        /// </summary>
        private class Orc : Creature
        {
            public Orc(string name)
            {
                Name = name;
                HitPoint = 80; // Orker er lidt svagere, men slår hårdt
            }

            protected override int CalculateBaseDamage()
            {
                // Orker slår hårdt! Base-skade på 3.
                return 3;
            }

            protected override int ApplyAttackBonus(int baseDamage)
            {
                int bonus = 0;
                if (AttackStrategy != null)
                {
                    
                    bonus = AttackStrategy.CalculateDamageBonus();
                }
                return baseDamage + bonus;
            }
        }

        /// <summary>
        /// Konkret IAttackable: En barrikade.
        /// Implementerer KUN IAttackable, IKKE Creature.
        /// </summary>
        private class Barricade : IAttackable
        {
            public int HitPoint { get; set; }
            public string Name { get; private set; }

            public Barricade(string name, int hp)
            {
                Name = name;
                HitPoint = hp;
            }

            public void ReceiveHit(int incomingHit)
            {
                // Har intet forsvar.
                this.HitPoint -= incomingHit;
                if (this.HitPoint < 0) this.HitPoint = 0;
                MyLogger.Instance.LogInfo($"{Name} (Barrikade) blev ramt for {incomingHit}. HP: {this.HitPoint}");
            }
        }
    }
}