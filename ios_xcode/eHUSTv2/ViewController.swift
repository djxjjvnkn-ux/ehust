import UIKit
import WebKit

class ViewController: UIViewController, WKNavigationDelegate, WKScriptMessageHandler {
    private var webView: WKWebView!

    private var stateFileURL: URL {
        let docs = FileManager.default.urls(for: .documentDirectory, in: .userDomainMask)[0]
        return docs.appendingPathComponent("user_state.json")
    }

    override var preferredStatusBarStyle: UIStatusBarStyle {
        return .lightContent
    }

    override func viewDidLoad() {
        super.viewDidLoad()
        view.backgroundColor = UIColor(red: 185/255.0, green: 28/255.0, blue: 28/255.0, alpha: 1.0)

        let contentController = WKUserContentController()
        contentController.add(self, name: "ehustStorage")

        // Inject previously saved Documents/user_state.json BEFORE index.html scripts execute
        if let savedData = try? Data(contentsOf: stateFileURL),
           let savedJson = String(data: savedData, encoding: .utf8),
           !savedJson.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
            let injectJS = "window.__EHUST_INITIAL_STATE__ = \(savedJson);"
            let userScript = WKUserScript(source: injectJS, injectionTime: .atDocumentStart, forMainFrameOnly: true)
            contentController.addUserScript(userScript)
        }

        let config = WKWebViewConfiguration()
        config.userContentController = contentController
        config.websiteDataStore = .default()
        config.preferences.setValue(true, forKey: "allowFileAccessFromFileURLs")

        webView = WKWebView(frame: view.bounds, configuration: config)
        webView.autoresizingMask = [.flexibleWidth, .flexibleHeight]
        webView.navigationDelegate = self
        webView.scrollView.contentInsetAdjustmentBehavior = .never
        webView.scrollView.bounces = false
        webView.isOpaque = false
        webView.backgroundColor = UIColor(red: 185/255.0, green: 28/255.0, blue: 28/255.0, alpha: 1.0)
        view.addSubview(webView)

        if let indexURL = Bundle.main.url(forResource: "index", withExtension: "html", subdirectory: "web") {
            let webDir = indexURL.deletingLastPathComponent()
            webView.loadFileURL(indexURL, allowingReadAccessTo: webDir)
        }
    }

    func userContentController(_ userContentController: WKUserContentController, didReceive message: WKScriptMessage) {
        guard message.name == "ehustStorage",
              let body = message.body as? [String: Any],
              let action = body["action"] as? String,
              action == "save",
              let payload = body["payload"] as? String,
              let data = payload.data(using: .utf8) else {
            return
        }
        try? data.write(to: stateFileURL, options: [.atomic])
    }
}
