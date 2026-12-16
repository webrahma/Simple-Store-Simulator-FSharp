namespace SimpleStore


open System
open System.Windows.Forms


module Program =


    [<STAThread>]
    [<EntryPoint>]
    let main _argv =
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(false)
        // Native dark title bars and scrollbars.
        Application.SetColorMode(SystemColorMode.Dark)
        // The layout uses fixed 96-DPI pixel sizes, so let Windows scale the whole window uniformly.
        Application.SetHighDpiMode(HighDpiMode.DpiUnawareGdiScaled) |> ignore


        use mainForm = UI.createMainForm ()
        Application.Run(mainForm)
        0


