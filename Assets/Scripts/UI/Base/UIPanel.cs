public class UIPanel : UIBase
{
    virtual public void Init()
    {
        bInitialized = true;
    }
    virtual public void Setup()
    {
        if (!bInitialized)
            Init();
    }

    virtual public void ShowPanel()
    {
        gameObject.SetActive(true);
        Setup();
    }
    virtual public void ClosePanel()
    {
        gameObject.SetActive(false);
    }
}
