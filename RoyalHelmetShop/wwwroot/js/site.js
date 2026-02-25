// ==== JAVASCRIPT CHO CHATBOX AI ====
document.addEventListener("DOMContentLoaded", function () {
    const bubble = document.getElementById("chat-bubble");
    const chatWindow = document.getElementById("chat-window"); // ĐỔI TÊN: tránh conflict với global window
    const closeBtn = document.getElementById("close-chat");
    const sendBtn = document.getElementById("chat-send");
    const input = document.getElementById("chat-input");
    const chatBody = document.getElementById("chat-body");

    // Đảm bảo các element tồn tại
    if (!bubble || !chatWindow || !closeBtn || !sendBtn || !input || !chatBody) {
        return;
    }

    // 1. Mở/Đóng cửa sổ chat
    bubble.addEventListener("click", () => {
        chatWindow.classList.toggle("active");
    });

    closeBtn.addEventListener("click", () => {
        chatWindow.classList.remove("active");
    });

    // 2. Xử lý Gửi tin nhắn
    sendBtn.addEventListener("click", sendMessage);
    input.addEventListener("keypress", function (e) {
        if (e.key === "Enter") {
            sendMessage();
        }
    });

    async function sendMessage() {
        const messageText = input.value.trim();
        if (messageText === "") return;

        appendMessage(messageText, "user");
        input.value = "";
        appendMessage("Bot đang gõ...", "loading");

        try {
            const response = await fetch('/Chat/AskGemini', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify({ message: messageText })
            });

            if (!response.ok) {
                throw new Error('Network response was not ok');
            }

            const result = await response.json();
            removeLoadingMessage();

            if (result.success) {
                appendMessage(result.message, "bot");
            } else {
                appendMessage("Lỗi: " + result.message, "bot");
            }
        } catch (error) {
            removeLoadingMessage();
            appendMessage("Xin lỗi, tôi không thể kết nối đến máy chủ AI.", "bot");
            console.error('Fetch error:', error);
        }
    }

    function appendMessage(text, type) {
        const messageDiv = document.createElement("div");
        messageDiv.classList.add("chat-message", type);
        messageDiv.textContent = text;
        chatBody.appendChild(messageDiv);
        chatBody.scrollTop = chatBody.scrollHeight;
    }

    function removeLoadingMessage() {
        const loadingMsg = chatBody.querySelector(".loading");
        if (loadingMsg) {
            chatBody.removeChild(loadingMsg);
        }
    }
});

// ==== JAVASCRIPT CHO TOAST - OPTIMIZED ====
/**
 * Hiển thị Toast notification với Material 3.0 style
 * @param {string} message - Nội dung thông báo
 * @param {string} type - 'success', 'danger', 'info', 'warning'
 */
function showToast(message, type = 'success') {
    const toastContainer = document.querySelector('.toast-container');
    if (!toastContainer) {
        console.warn('Toast container not found');
        return;
    }

    // Tạo toast element
    const toastEl = document.createElement('div');
    toastEl.className = `toast custom-toast`;
    toastEl.setAttribute('role', 'alert');
    toastEl.setAttribute('aria-live', 'assertive');
    toastEl.setAttribute('aria-atomic', 'true');

    // Xác định màu sắc dựa trên type
    let bgColor, textColor, icon;
    switch (type) {
        case 'success':
            bgColor = '#00c853';
            textColor = 'white';
            icon = 'fa-check-circle';
            break;
        case 'danger':
            bgColor = '#dc2626';
            textColor = 'white';
            icon = 'fa-exclamation-circle';
            break;
        case 'warning':
            bgColor = '#f59e0b';
            textColor = 'white';
            icon = 'fa-warning';
            break;
        case 'info':
        default:
            bgColor = '#2563eb';
            textColor = 'white';
            icon = 'fa-info-circle';
    }

    // Toast header
    const toastHeader = document.createElement('div');
    toastHeader.className = 'toast-header';
    toastHeader.style.backgroundColor = bgColor;
    toastHeader.style.color = textColor;
    toastHeader.style.border = 'none';

    // Icon + Title
    const titleContainer = document.createElement('div');
    titleContainer.className = 'me-auto d-flex align-items-center gap-2';

    const iconEl = document.createElement('i');
    iconEl.className = `fas ${icon}`;
    iconEl.style.fontSize = '1.2rem';

    const titles = {
        'success': 'Thành công',
        'danger': 'Lỗi',
        'info': 'Thông tin',
        'warning': 'Cảnh báo'
    };

    const strongEl = document.createElement('strong');
    strongEl.textContent = titles[type] || 'Thông báo';
    strongEl.style.fontWeight = '600';

    titleContainer.appendChild(iconEl);
    titleContainer.appendChild(strongEl);

    // Close button
    const closeButton = document.createElement('button');
    closeButton.className = 'btn-close';
    closeButton.style.filter = textColor === 'white' ? 'brightness(0) invert(1)' : 'none';
    closeButton.setAttribute('data-bs-dismiss', 'toast');
    closeButton.setAttribute('aria-label', 'Close');

    // Toast body
    const toastBody = document.createElement('div');
    toastBody.className = 'toast-body';
    toastBody.style.backgroundColor = bgColor;
    toastBody.style.color = textColor;
    toastBody.style.borderRadius = '0 0 12px 12px';
    toastBody.style.paddingTop = '0';
    toastBody.textContent = message;

    // Lắp ráp
    toastHeader.appendChild(titleContainer);
    toastHeader.appendChild(closeButton);
    toastEl.appendChild(toastHeader);
    toastEl.appendChild(toastBody);
    toastContainer.appendChild(toastEl);

    // Kích hoạt Bootstrap Toast
    const toast = new bootstrap.Toast(toastEl, {
        delay: 5000,
        animation: true
    });

    toast.show();

    // Dọn dẹp sau khi đóng
    toastEl.addEventListener('hidden.bs.toast', function () {
        if (toastContainer.contains(toastEl)) {
            toastContainer.removeChild(toastEl);
        }
    });
}

// ==== TỰ ĐỘNG HIỂN THỊ TOAST TỪ TEMPDATA ====
document.addEventListener('DOMContentLoaded', function () {
    // Kiểm tra TempData Success
    const successInput = document.getElementById('tempDataSuccess');
    if (successInput && successInput.value) {
        showToast(successInput.value, 'success');
    }

    // Kiểm tra TempData Error
    const errorInput = document.getElementById('tempDataError');
    if (errorInput && errorInput.value) {
        showToast(errorInput.value, 'danger');
    }
});