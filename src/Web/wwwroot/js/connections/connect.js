import { openPluggyConnect } from "../providers/pluggy/pluggy-connector.js";

const card = document.querySelector(".connection-card");
const button = document.querySelector("#connect-button");
const status = document.querySelector("#connection-status");
const antiforgeryToken = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

let successReported = false;
let sessionAccessed = false;

function showStatus(message, state) {
    status.textContent = message;
    status.dataset.state = state;
}

async function post(url, body) {
    const response = await fetch(url, {
        method: "POST",
        credentials: "same-origin",
        headers: {
            "RequestVerificationToken": antiforgeryToken,
            ...(body ? { "Content-Type": "application/json" } : {})
        },
        ...(body ? { body: JSON.stringify(body) } : {})
    });

    if (!response.ok) {
        const result = await response.json();
        throw new Error(result.message || "Não foi possível concluir a solicitação.");
    }

    return response.status === 204 ? null : response.json();
}

button.addEventListener("click", async () => {
    button.disabled = true;
    showStatus("Preparando a conexão...", "loading");

    try {
        const oauthRedirectUri = window.location.href;
        const access = await post(card.dataset.accessUrl, { oauthRedirectUri });
        sessionAccessed = true;
        if (!access.connectToken) {
            throw new Error("Não foi possível iniciar a conexão.");
        }

        openPluggyConnect(access.connectToken, oauthRedirectUri, access.includeSandbox, {
            onOpen: () => showStatus("Siga as instruções no widget para conectar sua instituição.", "loading"),
            onSuccess: async (result) => {
                successReported = true;
                showStatus("Enviando os dados da conexão...", "loading");

                const connector = result?.item?.connector;
                const externalId = result?.item?.id;
                if (!externalId || !connector?.id || !connector?.name) {
                    showStatus("Não foi possível identificar a instituição. Inicie uma nova conexão.", "error");
                    return;
                }

                try {
                    await post(card.dataset.completeUrl, {
                        provider: "pluggy",
                        institutionId: String(connector.id),
                        institutionName: connector.name,
                        externalId
                    });
                    showStatus("Conexão ativada com sucesso. Você já pode retornar ao aplicativo.", "success");
                } catch {
                    showStatus("Não foi possível enviar os dados da conexão. Retorne ao aplicativo e tente iniciar uma nova conexão.", "error");
                }
            },
            onClose: async () => {
                if (successReported) {
                    return;
                }

                try {
                    await post(card.dataset.closeUrl);
                    showStatus("Conexão cancelada. Você pode retornar ao aplicativo.", "error");
                } catch {
                    showStatus("A conexão foi encerrada, mas não foi possível confirmar o cancelamento. Retorne ao aplicativo.", "error");
                }
            },
            onError: () => {
                showStatus("Ocorreu um erro durante a autenticação. Retorne ao aplicativo e inicie uma nova conexão.", "error");
            }
        });
    } catch (error) {
        if (!sessionAccessed) {
            button.disabled = false;
        }
        const message = sessionAccessed
            ? "Não foi possível carregar o serviço de conexão. Retorne ao aplicativo e inicie uma nova conexão."
            : error.message || "Não foi possível iniciar a conexão. Tente novamente mais tarde.";
        showStatus(message, "error");
    }
});
