using Nithin.Core;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nithin.Currency
{
    public class CurrencySystem : MonoBehaviour
    {
        public int currency { get; private set; }

        [SerializeField] private int currencyAmount;

        private void OnEnable()
        {
            GameEvents.OnPlayerSaveDataLoaded += UpdateCurrency;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerSaveDataLoaded -= UpdateCurrency;
        }

        private void UpdateCurrency(PlayerSaveData obj)
        {
            currency = obj.currencyAmount;
            Debug.Log($"---currency = {currency}");
        }

        public bool TrySpendCoins(int amount)
        {
            if (currency == 0 || amount > currency)
            {
                return false;
            }
            currency -= amount;
            GameEvents.OnCurrencyUpdated(currency);

            return true;
        }

        public void AddCoins(int addedAmount)
        {
            currency += addedAmount;
            GameEvents.OnCurrencyUpdated(currency);
        }
    }
}