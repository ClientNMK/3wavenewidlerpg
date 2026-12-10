using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
using BackEnd;

public enum StoreType
{
    GoogleStore = 1,
    IOS,
}

// Unity IAP 결제 + 뒤끝 영수증 검증
public class IAPManager : Singleton<IAPManager>, IDetailedStoreListener
{
    IStoreController controller = null;

    // success, productId, transactionId
    Action<bool, string, string> onPurchaseResult = null;
    public bool IsPurchasing { get { return onPurchaseResult != null; } }

    public void Init(List<string> _productIds)
    {
        var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
        foreach (string productId in _productIds)
            builder.AddProduct(productId, ProductType.Consumable);

        UnityPurchasing.Initialize(this, builder);
    }

    public void PurchaseProduct(string _productId, Action<bool, string, string> _onResult)
    {
        if (IsPurchasing)
            return;

        if (Application.isEditor)
        {
            _onResult?.Invoke(true, _productId, string.Empty);
            return;
        }

        Product product = controller?.products.WithID(_productId);
        if (product == null || !product.availableToPurchase)
        {
            _onResult?.Invoke(false, _productId, string.Empty);
            return;
        }

        onPurchaseResult = _onResult;
        controller.InitiatePurchase(product);
    }

    public string GetPrice(string _productId)
    {
        Product product = controller?.products.WithID(_productId);
        return product != null ? product.metadata.localizedPriceString : string.Empty;
    }

    public void OnInitialized(IStoreController _controller, IExtensionProvider _extensions)
    {
        controller = _controller;
    }
    public void OnInitializeFailed(InitializationFailureReason error) { Debug.LogError("[IAP] Init failed : " + error); }
    public void OnInitializeFailed(InitializationFailureReason error, string message) { Debug.LogError($"[IAP] Init failed : {error} {message}"); }

    public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs _args)
    {
        // 유저 데이터 로드 전(타이틀)에는 보류 → 인게임 진입 후 재처리
        if (GameManager.Instance.gameType != GameType.InGame)
            return PurchaseProcessingResult.Pending;

        Product product = _args.purchasedProduct;
#if UNITY_IOS
        BackendReturnObject validation = Backend.Receipt.IsValidateApplePurchase(product.receipt, product.definition.id);
#else
        BackendReturnObject validation = Backend.Receipt.IsValidateGooglePurchase(product.receipt, product.definition.id);
#endif
        bool isSuccess = validation.IsSuccess();
        if (!isSuccess)
            Debug.LogError("[IAP] Receipt validation failed : " + validation);

        InvokeResult(isSuccess, product.definition.id, product.transactionID);
        return isSuccess ? PurchaseProcessingResult.Complete : PurchaseProcessingResult.Pending;
    }

    public void OnPurchaseFailed(Product _product, PurchaseFailureReason _reason)
    {
        InvokeResult(false, _product.definition.id, string.Empty);
    }
    public void OnPurchaseFailed(Product _product, PurchaseFailureDescription _description)
    {
        InvokeResult(false, _product.definition.id, string.Empty);
    }

    void InvokeResult(bool _isSuccess, string _productId, string _transactionId)
    {
        Action<bool, string, string> action = onPurchaseResult;
        onPurchaseResult = null;
        action?.Invoke(_isSuccess, _productId, _transactionId);
    }
}
