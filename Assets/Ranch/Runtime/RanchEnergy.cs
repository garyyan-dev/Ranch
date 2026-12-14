using System;
using UnityEngine;

namespace BorderCollieRanch
{
    public enum RanchWork { None, Harvest, Shear, Sow, Feed }

    [Serializable]
    public sealed class RanchEnergySave
    {
        public int Player, Meals, DogFood;
        public int[] Dogs;
    }

    internal sealed class RanchEnergy
    {
        public const int Full = 100;
        public const int RestGain = 45;
        public const int MealGain = 35;
        public const int MealPrice = 4;
        public const int DogFoodPrice = 3;
        public const int SendDogCost = 5;
        public const int HerdCost = 10;
        public const int ReturnCost = 12;
        public const int ChaseCost = 6;
        readonly int[] dogs = new int[RanchDog.BreedCount];

        public int Player { get; private set; } = Full;
        public int Meals { get; private set; } = 2;
        public int DogFood { get; private set; } = 2;

        public RanchEnergy() => Array.Fill(dogs, Full);
        public int Dog(DogBreed breed) => dogs[(int)breed];

        static int WorkCost(RanchWork work) => work switch
        {
            RanchWork.Harvest => 15,
            RanchWork.Shear => 8,
            RanchWork.Sow => 12,
            RanchWork.Feed => 4,
            _ => 0
        };

        public bool CanWork(RanchWork work) => Player >= WorkCost(work);

        public bool TryWork(RanchWork work)
            => TrySpendPlayer(WorkCost(work));

        public bool TrySpendPlayer(int amount)
        {
            if (Player < amount)
                return false;
            Player -= amount;
            return true;
        }

        public bool TrySpendDog(DogBreed breed, int amount)
        {
            if (Dog(breed) < amount)
                return false;
            dogs[(int)breed] -= amount;
            return true;
        }

        public bool CanRest(DogBreed breed) => Player < Full || Dog(breed) < Full;

        public void Rest(DogBreed breed, bool withDog)
        {
            Player = Mathf.Min(Full, Player + RestGain);
            if (withDog) dogs[(int)breed] = Mathf.Min(Full, Dog(breed) + RestGain);
        }

        public bool Eat()
        {
            if (Player == Full || Meals <= 0)
                return false;
            Meals--;
            Player = Mathf.Min(Full, Player + MealGain);
            return true;
        }

        public bool FeedDog(DogBreed breed)
        {
            if (Dog(breed) == Full || DogFood <= 0)
                return false;
            DogFood--;
            dogs[(int)breed] = Mathf.Min(Full, Dog(breed) + MealGain);
            return true;
        }

        public void AddMeal() => Meals++;
        public void AddDogFood() => DogFood++;

        public RanchEnergySave Capture() => new() { Player = Player, Meals = Meals, DogFood = DogFood, Dogs = (int[])dogs.Clone() };

        public void Restore(RanchEnergySave save)
        {
            if (save == null)
                return;
            Player = Mathf.Clamp(save.Player, 0, Full);
            Meals = Mathf.Max(0, save.Meals);
            DogFood = Mathf.Max(0, save.DogFood);
            if (save.Dogs != null)
                for (int i = 0; i < Mathf.Min(dogs.Length, save.Dogs.Length); i++)
                    dogs[i] = Mathf.Clamp(save.Dogs[i], 0, Full);
        }
    }
}
