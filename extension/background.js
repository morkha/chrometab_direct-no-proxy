"use strict";
const HOST = "ir.directtab.chrome";
async function displayError(message) {
  const page = chrome.runtime.getURL("options.html");
  await chrome.tabs.create({url: page + "#error=" + encodeURIComponent(message)});
}
function send(message) {
  return new Promise((resolve, reject) => {
    chrome.runtime.sendNativeMessage(HOST, message, response => {
      if (chrome.runtime.lastError) {
        reject(new Error(chrome.runtime.lastError.message));
      } else if (!response || !response.ok) {
        reject(new Error(response?.error || "No response from native helper."));
      } else {
        resolve(response);
      }
    });
  });
}
chrome.action.onClicked.addListener(async tab => {
  try {
    const url = new URL(tab.url);
    if (!["http:", "https:"].includes(url.protocol)) {
      throw new Error("فقط صفحات HTTP و HTTPS پشتیبانی می‌شوند.");
    }
    await send({action:"open", url:url.href});
  } catch (error) {
    await displayError(error.message || String(error));
  }
});
