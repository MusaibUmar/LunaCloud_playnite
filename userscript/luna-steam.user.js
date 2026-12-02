// ==UserScript==
// @name         Amazon Luna on Steam
// @namespace    https://github.com/MusaibUmar/LunaCloud_playnite
// @version      1.0.0
// @description  Shows a banner on Steam store pages when a game is free to claim with Prime or playable on Amazon Luna. Unofficial.
// @author       MusaibUmar
// @license      MIT
// @match        https://store.steampowered.com/app/*
// @icon         https://store.steampowered.com/favicon.ico
// @grant        GM_xmlhttpRequest
// @grant        GM_getValue
// @grant        GM_setValue
// @grant        GM_registerMenuCommand
// @connect      luna-api.lunaplaynite.workers.dev
// @run-at       document-idle
// @homepageURL  https://github.com/MusaibUmar/LunaCloud_playnite#steam-store-banner
// @supportURL   https://github.com/MusaibUmar/LunaCloud_playnite/issues
// @updateURL    https://raw.githubusercontent.com/MusaibUmar/LunaCloud_playnite/main/userscript/luna-steam.user.js
// @downloadURL  https://raw.githubusercontent.com/MusaibUmar/LunaCloud_playnite/main/userscript/luna-steam.user.js
// ==/UserScript==

// Privacy: the only request is a daily download of the public Luna catalogue for your country
// from the Luna Playnite API. Which Steam pages you visit is never sent anywhere: matching
// happens here in your browser.

(function () {
  "use strict";

  const API = "https://luna-api.lunaplaynite.workers.dev";
  const CACHE_HOURS = 24;
  const COUNTRIES = ["US", "GB", "CA", "DE", "AT", "LU", "FR", "IT", "ES", "PT", "PL", "NL", "BE", "SE",
    "AU", "BR", "EG", "IN", "JP", "MX", "SG", "SA", "TR", "AE", "ZA", "IE"];
  const STORES = { amazon: "Amazon Games", epic: "Epic Games Store", gog: "GOG", legacy: "Legacy Games",
    ubisoft: "Ubisoft Connect", ea: "EA app", steam: "Steam", battlenet: "Battle.net" };

  // ---- matching ----
  // Exact match after normalising: case, trademark signs, punctuation, "&"/"and", and common
  // edition suffixes. No fuzzy matching, so a banner never appears on the wrong game.
  const EDITIONS = /\s+(?:the\s+)?(?:(?:(?:digital\s+)?deluxe|definitive|complete|ultimate|standard|enhanced|gold|anniversary|special|premium|legendary|goty|game of the year|fully loaded|party)\s+edition|goty|game of the year|director'?s cut|deluxe)$/;
  function normalize(name) {
    return String(name || "")
      .toLowerCase()
      .normalize("NFKD").replace(/[\u0300-\u036f]/g, "")
      .replace(/[™®©]/g, "")
      .replace(/&/g, " and ")
      .replace(/[’`]/g, "'")
      .replace(/[^a-z0-9' ]+/g, " ")
      .replace(/\s+/g, " ")
      .trim();
  }
  function keys(name) {
    const n = normalize(name);
    const out = new Set([n, n.replace(/'/g, "")]);
    const stripped = n.replace(EDITIONS, "").trim();
    if (stripped && stripped !== n) { out.add(stripped); out.add(stripped.replace(/'/g, "")); }
    return [...out].filter(Boolean);
  }
  function buildIndex(games) {
    const index = new Map();
    for (const g of games) for (const k of keys(g.name)) {
      if (!index.has(k)) index.set(k, []);
      if (!index.get(k).includes(g)) index.get(k).push(g);
    }
    return index;
  }
  function findMatches(index, steamName) {
    const found = [];
    for (const k of keys(steamName)) for (const g of index.get(k) || []) if (!found.includes(g)) found.push(g);
    return found;
  }
  // ---- end matching ----

  function guessCountry() {
    const saved = GM_getValue("country", "");
    if (COUNTRIES.includes(saved)) return saved;
    // Steam's own store country (the one it prices in), from the page config.
    try {
      const steam = String(JSON.parse(document.getElementById("application_config").dataset.config).COUNTRY || "").toUpperCase();
      if (COUNTRIES.includes(steam)) return steam;
    } catch { /* no config on this page */ }
    const fromLang = (navigator.languages || [navigator.language]).map((l) => (l || "").split("-")[1]).find((c) => c && COUNTRIES.includes(c.toUpperCase()));
    return fromLang ? fromLang.toUpperCase() : "US";
  }

  function request(url) {
    return new Promise((resolve, reject) => GM_xmlhttpRequest({
      method: "GET", url, timeout: 20000,
      onload: (r) => (r.status === 200 ? resolve(r.responseText) : reject(new Error("HTTP " + r.status))),
      onerror: () => reject(new Error("network error")), ontimeout: () => reject(new Error("timeout")),
    }));
  }

  async function catalogue(country) {
    const cached = GM_getValue("catalogue", null);
    if (cached && cached.country === country && Date.now() - cached.at < CACHE_HOURS * 36e5) return cached.games;
    try {
      const doc = JSON.parse(await request(`${API}/games?region=${country}`));
      const games = (doc.games || []).map((g) => ({
        name: g.name, category: g.category, url: g.url,
        claim_end: g.claim_end || null, claim_store: g.claim_store || null,
      }));
      GM_setValue("catalogue", { country, at: Date.now(), games });
      return games;
    } catch (e) {
      console.warn("[Luna on Steam] catalogue download failed:", e);
      return cached ? cached.games : []; // stale beats nothing
    }
  }

  function line(g) {
    if (g.category === "claims") {
      const end = g.claim_end ? new Date(g.claim_end) : null;
      if (end && end.getTime() < Date.now()) return null;
      const until = end ? " until " + end.toLocaleDateString(undefined, { day: "numeric", month: "short" }) : "";
      const store = STORES[g.claim_store] ? ` · redeemed on ${STORES[g.claim_store]}` : "";
      return { title: `Free to claim with Prime${until}`, sub: `Amazon Luna free game${store}`, cta: "Claim on Luna", url: g.url };
    }
    const plan = g.category === "premium" ? "Luna Premium" : "Prime (Luna Standard)";
    return { title: `Playable on Amazon Luna with ${plan}`, sub: "Cloud streaming in your browser: no download, but you don't own a copy", cta: "Play on Luna", url: g.url };
  }

  function render(lines, country) {
    document.getElementById("luna-on-steam")?.remove();
    if (!lines.length) return;
    const box = document.createElement("div");
    box.id = "luna-on-steam";
    box.style.cssText = "margin:0 0 16px;padding:12px 16px;border-radius:4px;background:linear-gradient(90deg,#4b1fa0,#2a1b54);color:#fff;font-family:'Motiva Sans',Arial,sans-serif;box-shadow:0 0 0 1px #7b3fe4 inset";
    for (const l of lines) {
      const row = document.createElement("div");
      row.style.cssText = "display:flex;align-items:center;gap:14px;justify-content:space-between;padding:4px 0";
      const text = document.createElement("div");
      const t = document.createElement("div"); t.textContent = l.title; t.style.cssText = "font-size:15px;font-weight:bold";
      const s = document.createElement("div"); s.textContent = l.sub; s.style.cssText = "font-size:12px;color:#d6c8ff";
      text.append(t, s);
      const a = document.createElement("a");
      a.textContent = l.cta + " ›"; a.target = "_blank"; a.rel = "noopener noreferrer";
      if (/^https:\/\/luna\.amazon\.[a-z.]+\//.test(l.url || "")) a.href = l.url;
      a.style.cssText = "flex:none;padding:8px 14px;border-radius:3px;background:#a47cff;color:#120a2a;font-weight:bold;text-decoration:none;font-size:13px";
      row.append(text, a);
      box.append(row);
    }
    const foot = document.createElement("div");
    foot.textContent = `Unofficial · Luna ${country} catalogue · change country in your userscript manager's menu`;
    foot.style.cssText = "font-size:11px;color:#a99bd6;margin-top:6px";
    box.append(foot);
    const anchor = document.getElementById("game_area_purchase") || document.querySelector(".game_area_purchase_game_wrapper");
    if (anchor) anchor.parentNode.insertBefore(box, anchor);
  }

  async function run() {
    const nameEl = document.getElementById("appHubAppName") || document.querySelector(".apphub_AppName");
    if (!nameEl) return;
    const country = guessCountry();
    const games = await catalogue(country);
    const lines = findMatches(buildIndex(games), nameEl.textContent).map(line).filter(Boolean);
    render(lines, country);
  }

  GM_registerMenuCommand("Set Luna country", () => {
    const answer = prompt(`Your Amazon Luna country (one of: ${COUNTRIES.join(", ")})`, guessCountry());
    const code = (answer || "").trim().toUpperCase();
    if (!COUNTRIES.includes(code)) return;
    GM_setValue("country", code);
    run();
  });

  run();
})();
