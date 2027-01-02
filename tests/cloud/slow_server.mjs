// Stands between the game and the LOCAL test Worker: a run with 77 kills is saved at once, but its first answer
// takes 5 seconds, so the game (3 s) has given up. The answer to the progress of a player with 4242 broken stones takes
// 2.5 seconds: late, but in time. Everything else goes straight through.
import http from "node:http";
let slow = true;
http.createServer((req, res) => {
  const chunks = [];
  req.on("data", (c) => chunks.push(c)).on("end", async () => {
    const body = Buffer.concat(chunks);
    const headers = { "Content-Type": "application/json", ...(req.headers.authorization ? { Authorization: req.headers.authorization } : {}) };
    const answer = await fetch("http://127.0.0.1:8787" + req.url, { method: req.method, headers, body: body.length ? body : undefined });
    const text = await answer.text();
    const late = slow && req.url === "/api/runs" && body.includes('"enemiesKilled":77');
    if (late) { slow = false; await new Promise((r) => setTimeout(r, 5000)); }
    if (req.url === "/api/progress/sync" && body.includes('"obstacles":4242')) await new Promise((r) => setTimeout(r, 2500));
    res.writeHead(answer.status, { "Content-Type": "application/json" }).end(text);
  });
}).listen(8788, "127.0.0.1");
