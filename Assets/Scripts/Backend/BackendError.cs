using BackEnd;

public class BackendError
{
    bool isError = false;

    public void Setup()
    {
        Backend.ErrorHandler.OnMaintenanceError = () => ShowErrPopup("서버 점검 중입니다.");
        Backend.ErrorHandler.OnTooManyRequestError = () => ShowErrPopup("과도한 요청이 감지되었습니다.");
        Backend.ErrorHandler.OnTooManyRequestByLocalError = () => ShowErrPopup("과도한 요청이 감지되었습니다.");
        Backend.ErrorHandler.OnOtherDeviceLoginDetectedError = () => ShowErrPopup("다른 기기에서 로그인되었습니다.");
    }

    public void ShowErrPopup(BackendReturnObject _bro)
    {
        ShowErrPopup($"statusCode : {_bro.GetStatusCode()}\nerrCode : {_bro.GetErrorCode()}\nmsg : {_bro.GetMessage()}");
    }

    // 치명적 오류 : 확인 시 게임 종료
    public void ShowErrPopup(string _context)
    {
        if (isError)
            return;

        isError = true;
        PopupManager.Instance.ShowPopup<UIConfirmPopup>()
            .Setup("오류", _context)
            .SetConfirm("종료", GameManager.Instance.QuitApplication);
    }
}
