(function () {
  "use strict";

  var http = require("node:http");
  var fs = require("node:fs");
  var path = require("node:path");
  var root = __dirname;
  var backendPort = Number(process.env.OMAR_BACKEND_PORT || 5081);
  var contentTypes = {
    ".css": "text/css; charset=utf-8",
    ".html": "text/html; charset=utf-8",
    ".ico": "image/x-icon",
    ".js": "text/javascript; charset=utf-8",
    ".png": "image/png",
    ".svg": "image/svg+xml"
  };

  function writeJson(response, status, body) {
    response.writeHead(status, { "Content-Type": "application/json; charset=utf-8" });
    response.end(JSON.stringify(body));
  }

  function proxyApi(request, response, url) {
    var proxyRequest = http.request({
      hostname: "127.0.0.1",
      port: backendPort,
      method: request.method,
      path: url.pathname + url.search,
      headers: Object.assign({}, request.headers, { host: "127.0.0.1:" + backendPort })
    }, function (proxyResponse) {
      response.writeHead(proxyResponse.statusCode, proxyResponse.headers);
      proxyResponse.pipe(response);
    });

    proxyRequest.on("error", function () {
      writeJson(response, 502, {
        error: "server_unavailable",
        message: "الخادم المحلي غير متاح. تأكد من تشغيله ثم حاول مرة أخرى."
      });
    });
    request.pipe(proxyRequest);
  }

  function serveStatic(request, response, url) {
    var pathname;
    var filePath;
    var relativePath;
    var extension;

    if (request.method !== "GET" && request.method !== "HEAD") {
      response.writeHead(405, { Allow: "GET, HEAD" });
      response.end();
      return;
    }

    try {
      pathname = decodeURIComponent(url.pathname);
    } catch (error) {
      response.writeHead(400);
      response.end();
      return;
    }

    if (pathname === "/") {
      pathname = "/index.html";
    }
    if (pathname !== "/index.html" &&
        pathname.indexOf("/js/") !== 0 &&
        pathname.indexOf("/css/") !== 0 &&
        pathname.indexOf("/logo/") !== 0) {
      response.writeHead(404);
      response.end();
      return;
    }

    filePath = path.resolve(root, "." + pathname);
    relativePath = path.relative(root, filePath);
    if (relativePath === ".." ||
        relativePath.indexOf(".." + path.sep) === 0 ||
        path.isAbsolute(relativePath) ||
        (relativePath !== "index.html" &&
         ["js", "css", "logo"].indexOf(relativePath.split(path.sep)[0]) === -1)) {
      response.writeHead(404);
      response.end();
      return;
    }

    fs.stat(filePath, function (error, stats) {
      if (error || !stats.isFile()) {
        response.writeHead(404);
        response.end();
        return;
      }

      extension = path.extname(filePath).toLowerCase();
      response.writeHead(200, {
        "Content-Length": stats.size,
        "Content-Type": contentTypes[extension] || "application/octet-stream"
      });
      if (request.method === "HEAD") {
        response.end();
      } else {
        fs.createReadStream(filePath).pipe(response);
      }
    });
  }

  http.createServer(function (request, response) {
    var url = new URL(request.url, "http://127.0.0.1");
    if (url.pathname.indexOf("/api/") === 0) {
      proxyApi(request, response, url);
      return;
    }
    serveStatic(request, response, url);
  }).listen(5080, "127.0.0.1", function () {
    console.log("OMAR development UI proxy listening on http://127.0.0.1:5080");
    console.log("Forwarding /api/* to http://127.0.0.1:" + backendPort);
  });
}());