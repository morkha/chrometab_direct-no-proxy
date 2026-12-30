"use strict";
const status = document.getElementById("status");
const check = document.getElementById("check");
const fragment = new URLSearchParams(location.hash.slice(1));
if (fragment.has("error")) {
  document.getElementById("error").hidden = false;
  document.getElementById("errorText").textContent = fragment.get("error");
}
check.addEventListener("click", () => {
  check.disabled = true;
  status.textContent = "در حال بررسی...";
  chrome.runtime.sendNativeMessage("ir.directtab.chrome", {action:"status"}, response => {
    check.disabled = false;
    const err = chrome.runtime.lastError;
    if (err || !response?.ok) {
      status.textContent = "برنامه آماده نیست. " + (err?.message || response?.error || "Install.cmd را اجرا کنید.");
      return;
    }
    status.textContent = "برنامه ویندوز و مسیر Chrome پیدا شدند. برای تأیید مسیر شبکه، IP یا net-export را بررسی کنید.";
  });
});
