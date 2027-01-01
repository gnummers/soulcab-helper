import assert from "node:assert/strict";
import { test } from "node:test";
import { createBugHandler } from "../src/bugs.js";
import { createHandler } from "../src/routes.js";
import { createFakeStore } from "../src/store-fake.js";

const SITE = "https://soulcab.muthur.us.in";
const SALT = "0123456789abcdef0123456789abcdef";

const takeoff = (origin, method = "POST") =>
  new Request("https://helper.soulcab.muthur.us.in/v1/takeoff", {
    method,
    headers: { "content-type": "application/json", origin, "sec-fetch-site": "same-site" },
    ...(method === "POST" ? { body: JSON.stringify({ name: "Mia Farwalker", realm: "EU-PvE" }) } : {}),
  });

test("SITE_ORIGIN is the one website whose removal form is accepted", async () => {
  const handler = createHandler({ store: createFakeStore(), env: { INSTALL_SALT: SALT, SITE_ORIGIN: SITE } });
  const ok = await handler(takeoff(SITE));
  assert.equal(ok.status, 200);
  assert.equal(ok.headers.get("access-control-allow-origin"), SITE);
  assert.equal((await handler(takeoff(SITE, "OPTIONS"))).status, 204);
  assert.equal((await handler(takeoff("https://wuber.io"))).status, 403);
  assert.equal((await handler(takeoff("https://wuber.io", "OPTIONS"))).status, 403);
});

test("the bug form follows SITE_ORIGIN too, and answers closed when it is off", async () => {
  const handler = createBugHandler({ store: null, env: { INSTALL_SALT: SALT, SITE_ORIGIN: SITE, BUG_INBOX: "off" } });
  const bug = (origin) =>
    new Request("https://helper.soulcab.muthur.us.in/v1/bug", {
      method: "POST",
      headers: { "content-type": "application/json", origin, "sec-fetch-site": "same-site" },
      body: "{}",
    });
  const closed = await handler(bug(SITE));
  assert.equal(closed.status, 503);
  assert.equal(closed.headers.get("access-control-allow-origin"), SITE);
  assert.equal((await handler(bug("https://wuber.io"))).status, 403);
});
