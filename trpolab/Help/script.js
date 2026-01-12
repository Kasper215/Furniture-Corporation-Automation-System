/**
 * TrpoLab Documentation Script
 * Simulates backend interaction and handles UI events.
 */

// Configuration for the mock backend
const BackendConfig = {
    apiUrl: "https://api.trpolab.local/v1",
    statusEndpoint: "/status",
    downloadEndpoint: "/download/latest"
};

// Mock Backend Service
const BackendService = {
    // Simulates checking server status
    checkStatus: async function () {
        console.log(`[API] Checking status: ${BackendConfig.apiUrl}${BackendConfig.statusEndpoint}`);

        return new Promise((resolve) => {
            setTimeout(() => {
                const isOnline = Math.random() > 0.05; // 95% uptime
                resolve({
                    status: isOnline ? "online" : "maintenance",
                    version: "2.1.0",
                    latency: Math.floor(Math.random() * 50) + 10 + "ms"
                });
            }, 800);
        });
    },

    // Simulates a file download via REST API
    downloadFile: async function () {
        console.log(`[API] Requesting file: ${BackendConfig.apiUrl}${BackendConfig.downloadEndpoint}`);

        // Simulate network latency (1.5s - 3s)
        const delay = Math.random() * 1500 + 1500;
        await new Promise(resolve => setTimeout(resolve, delay));

        // For local file systems (file://), using fetch() on local files often fails due to CORS/security.
        // Instead of fetching the blob, we will return the direct path and let the browser handle the download link.
        return {
            ok: true,
            status: 200,
            filename: "setup_firnutirecorp.exe",
            // We return the path instead of the blob data
            fileUrl: "./downloads/setup_firnutirecorp.exe"
        };
    }
};

// UI Controller
document.addEventListener('DOMContentLoaded', () => {
    initServerStatus();
    initDownloadButtons();
});

function initServerStatus() {
    const statusText = document.getElementById('status-text');
    const statusDot = document.getElementById('status-dot');

    if (!statusText || !statusDot) return;

    // Set initial state
    statusText.textContent = "Подключение...";
    statusDot.style.backgroundColor = "#ccc";

    // Call backend
    BackendService.checkStatus().then(data => {
        if (data.status === "online") {
            statusText.textContent = `API Онлайн (v${data.version})`;
            statusDot.style.backgroundColor = "#4CAF50"; // Green
            statusDot.classList.add("pulse");
        } else {
            statusText.textContent = "Сервис недоступен";
            statusDot.style.backgroundColor = "#F44336"; // Red
        }
    });
}

function initDownloadButtons() {
    const downloadBtns = document.querySelectorAll('.js-download-btn');

    downloadBtns.forEach(btn => {
        btn.addEventListener('click', async (e) => {
            e.preventDefault();

            // UI Loading State
            const originalText = btn.textContent;
            btn.classList.add('btn-loading');
            btn.textContent = "Загрузка..."; // Fallback text if css fails

            try {
                // Call API
                const response = await BackendService.downloadFile();

                if (response.ok) {
                    // Trigger Browser Download
                    const a = document.createElement('a');
                    a.style.display = 'none';
                    // Use the direct URL returned by our service
                    a.href = response.fileUrl;
                    a.download = response.filename;
                    document.body.appendChild(a);
                    a.click();

                    // Cleanup
                    document.body.removeChild(a);

                    console.log(`[App] Download started: ${response.filename}`);
                } else {
                    alert("Ошибка при скачивании файла.");
                }
            } catch (error) {
                console.error("Download failed:", error);
                alert("Ошибка сети. Попробуйте позже.");
            } finally {
                // Reset UI
                btn.classList.remove('btn-loading');
                btn.textContent = originalText;
            }
        });
    });
}
