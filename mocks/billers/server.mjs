import http from "node:http";
import crypto from "node:crypto";

const biller = process.env.BILLER_NAME || "MockBiller";
const port = Number(process.env.PORT || 8080);
const sharedSecret = process.env.SHARED_SECRET || "electroco-secret";

function signElectroCoV2(meterNumber, amountPiasters, reference) {
  return crypto
    .createHmac("sha256", sharedSecret)
    .update(`${meterNumber}:${amountPiasters}:${reference}`)
    .digest("hex");
}

const server = http.createServer(async (req, res) => {
  if (req.method === "GET" && req.url === "/health") {
    res.writeHead(200, { "content-type": "application/json" });
    res.end(JSON.stringify({ status: "ok", biller }));
    return;
  }

  if (req.method === "POST" && req.url === "/inquire") {
    let body = "";
    for await (const chunk of req) body += chunk;
    let payload = {};
    try { payload = JSON.parse(body || "{}"); } catch { /* handled as an invalid request below */ }
    const inputs = payload.customerInputs || {};
    const account = String(inputs.meterNumber ?? inputs.accountNumber ?? inputs.phoneNumber ?? "");
    if (!account || account.toUpperCase().endsWith("FAIL")) {
      res.writeHead(400, { "content-type": "application/json" });
      res.end(JSON.stringify({ status: "failed", message: "Account could not be inquired", biller }));
      return;
    }
    // Stable deterministic amount for repeatable local demos and integration tests.
    res.writeHead(200, { "content-type": "application/json" });
    res.end(JSON.stringify({ status: "ok", billAmount: 100, biller }));
    return;
  }

  if (req.method === "POST" && req.url === "/pay") {
    let body = "";
    for await (const chunk of req) body += chunk;
    let payload = {};
    try { payload = JSON.parse(body || "{}"); } catch { /* ignore */ }

    // ElectroCo v2 contract (Phase 2 change request): field names changed, amount in piasters, signed request.
    if (biller.toLowerCase() === "electroco") {
      const meterNumber = String(payload.meter_number ?? "");
      const amountPiasters = Number(payload.amount_piasters ?? 0);
      const reference = String(payload.reference ?? "");
      const signature = String(payload.signature ?? "");

      const expected = signElectroCoV2(meterNumber, amountPiasters, reference);
      if (!meterNumber || !amountPiasters || !reference || signature !== expected) {
        res.writeHead(400, { "content-type": "application/json" });
        res.end(JSON.stringify({ status: "failed", error_code: "INVALID_SIGNATURE_OR_PAYLOAD", message: "ElectroCo v2 rejected request" }));
        return;
      }

      if (meterNumber.toUpperCase().endsWith("FAIL")) {
        res.writeHead(400, { "content-type": "application/json" });
        res.end(JSON.stringify({ status: "failed", error_code: "ACCOUNT_REJECTED", message: "Account rejected by ElectroCo" }));
        return;
      }
      if (meterNumber.toUpperCase().endsWith("TIMEOUT")) {
        setTimeout(() => {
          res.writeHead(200, { "content-type": "application/json" });
          res.end(JSON.stringify({ status: "ok", transaction_ref: `ELECTROCO-LATE-${Date.now()}`, billed_amount_piasters: amountPiasters }));
        }, 15000);
        return;
      }

      const tx = `ELECTROCO-${Date.now()}-${Math.floor(Math.random() * 100000)}`;
      res.writeHead(200, { "content-type": "application/json" });
      res.end(JSON.stringify({ status: "ok", transaction_ref: tx, billed_amount_piasters: amountPiasters }));
      return;
    }

    // Generic mock contract (AquaCo / TopUpNet)
    const account = String(payload.accountIdentifier ?? "");
    const amount = Number(payload.amount ?? 0);

    if (account.toUpperCase().endsWith("FAIL")) {
      res.writeHead(400, { "content-type": "application/json" });
      res.end(JSON.stringify({ status: "failed", error_code: "ACCOUNT_REJECTED", message: "Account rejected by biller", biller }));
      return;
    }
    if (account.toUpperCase().endsWith("TIMEOUT")) {
      setTimeout(() => {
        res.writeHead(200, { "content-type": "application/json" });
        res.end(JSON.stringify({ status: "ok", transactionReference: `${biller}-LATE-${Date.now()}`, biller }));
      }, 15000);
      return;
    }

    const tx = `${biller.toUpperCase()}-${Date.now()}-${Math.floor(Math.random() * 100000)}`;
    res.writeHead(200, { "content-type": "application/json" });
    res.end(JSON.stringify({ status: "ok", transactionReference: tx, biller, received: { accountIdentifier: account, amount } }));
    return;
  }

  res.writeHead(404, { "content-type": "application/json" });
  res.end(JSON.stringify({ error: "not found", biller }));
});

server.listen(port, "0.0.0.0", () => {
  console.log(`${biller} mock listening on ${port}`);
});
