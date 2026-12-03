export function openPluggyConnect(connectToken, oauthRedirectUri, includeSandbox, callbacks) {
    if (typeof window.PluggyConnect !== "function") {
        throw new Error("Pluggy Connect SDK is unavailable.");
    }

    const pluggyConnect = new window.PluggyConnect({
        connectToken,
        language: "pt",
        oauthRedirectUri,
        includeSandbox,
        onOpen: callbacks.onOpen,
        onSuccess: callbacks.onSuccess,
        onClose: callbacks.onClose,
        onError: callbacks.onError
    });

    pluggyConnect.init();
    return pluggyConnect;
}
