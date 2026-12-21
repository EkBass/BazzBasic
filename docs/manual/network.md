## Network

**Note:**
httpbin.org is a good test address — it returns JSON showing what you sent. HTTPPOST sends Content-Type: application/json by default.


### HTTPGET
Allows you to send HTTP GET requests to a specified URL and retrieve the response as a string.

```vb
LET response$ = HTTPGET("https://httpbin.org/get")
PRINT response$
```
**Output:**
```
{
  "args": {},
  "headers": {
    "Host": "httpbin.org",
    "X-Amzn-Trace-Id": "Root=1-6999cff3-34d8f03c0661810224fe62db"
  },
  "origin": "84.231.65.52",
  "url": "https://httpbin.org/get"
}
```


### HTTPPOST
Allows you to send HTTP POST requests to a specified URL and retrieve the response as a string.

```vb
LET postResult$ = HTTPPOST("https://httpbin.org/post", "{""key"":""value""}")
PRINT postResult$
```
**Output;**
```
{
  "args": {},
  "data": "{\"key\":\"value\"}",
  "files": {},
  "form": {},
  "headers": {
    "Content-Length": "15",
    "Content-Type": "application/json; charset=utf-8",
    "Host": "httpbin.org",
    "X-Amzn-Trace-Id": "Root=1-6999d03a-3b47996d66ac7d8e65200a1e"
  },
  "json": {
    "key": "value"
  },
  "origin": "84.231.65.52",
  "url": "https://httpbin.org/post"
}
```


### Optional parameters: headers and timeout

Both `HTTPGET` and `HTTPPOST` accept two optional trailing arguments. The order is fixed — headers first, then timeout:

```
HTTPGET(url$ [, headers$] [, timeout])
HTTPPOST(url$, body$ [, headers$] [, timeout])
```

`headers$` is an array whose key/value pairs are sent as request headers. `timeout` is the number of seconds to wait for the response; the default is 30, and `0` (or less) means no limit. Because timeout comes after headers, pass an empty array if you want a custom timeout without sending any headers.

```vb
' Custom headers
DIM headers$
headers$("Authorization") = "Bearer mytoken"
LET res$ = HTTPGET("https://api.example.com/data", headers$)

' Longer timeout for a slow endpoint, e.g. a local LLM via Ollama.
' Note the empty headers array h$ so the timeout lands in the right slot.
DIM body$
body$("model")              = "llama3.2"   ' a model you have pulled in Ollama
body$("messages,0,role")    = "user"
body$("messages,0,content") = "Say hi in three words."
DIM h$
LET raw$ = HTTPPOST("http://localhost:11434/v1/chat/completions", ASJSON(body$), h$, 120)

DIM result$
LET count$ = ASARRAY(result$, raw$)
PRINT result$("choices,0,message,content")
```

If the timeout is exceeded, the call returns an empty string and `HTTPERROR` holds a message such as `timed out after 120 s`. See below.


### HTTPERROR
Returns the error message of the latest `HTTPGET` or `HTTPPOST` call, or an empty string if that call succeeded. Parentheses are optional: `HTTPERROR` and `HTTPERROR()` are the same.

A server that is down or unreachable is not a bug in your program, so `HTTPGET` and `HTTPPOST` do **not** stop the program when the request fails. They return an empty string and store the reason in `HTTPERROR`. Your program decides what to do next.

```vb
LET res$ = HTTPGET("https://example.com/feed")
IF HTTPERROR <> "" THEN
    PRINT "Source is down: "; HTTPERROR
ELSE
    PRINT res$
END IF
```

Every `HTTPGET` / `HTTPPOST` call resets `HTTPERROR`, so read it right after the call you want to check.

**What counts as an error:**

| Situation | Result |
|-----------|--------|
| Invalid URL (empty, or not `http://` / `https://`) | **Program stops** with an error and line number — this is a mistake in your code |
| No connection, unknown host, connection dropped | Returns `""`, `HTTPERROR` holds the reason |
| Timeout exceeded | Returns `""`, `HTTPERROR` = `timed out after N s` |
| Server answers with an error status (404, 500…) | **Not an error.** Returns the server's response body (often an HTML error page), `HTTPERROR` is `""` |

**Note:** An empty result alone does not tell you that something went wrong — a server can also answer successfully with an empty body. Check `HTTPERROR` when the difference matters.


## HTTP Server (LISTEN)

BazzBasic can act as a small HTTP server to receive requests from a browser-side HTML page, another program, or another computer. The typical use is local glue: a static HTML page on the user's machine talks to BazzBasic via `fetch()`.

By default the server is bound to `127.0.0.1` — only programs on the same computer can reach it, and no admin rights are needed on Windows. It can also listen on the network; see [Listening on the network](#listening-on-the-network) below.

### Commands

| Command | Description |
|---------|-------------|
| `STARTLISTEN port` | Open the given port on `127.0.0.1`. `GETREQUEST()` will block forever until a request arrives. |
| `STARTLISTEN port, timeout_ms` | Same, but `GETREQUEST()` returns an empty string if no request arrives within the timeout. `0` = wait forever. |
| `STARTLISTEN port, timeout_ms, host$` | Listen on the given host instead of `127.0.0.1`. `"*"` = all network interfaces. See below. |
| `GETREQUEST()` | Block until a request arrives, then return the **POST/PUT/PATCH body** or the **GET query string** (without the leading `?`). Returns `""` on timeout. |
| `SENDRESPONSE str$` | Send `200 OK` with the given body, `Content-Type: text/plain; charset=utf-8`, and CORS headers. Must be called after each `GETREQUEST()` so the browser does not hang. |
| `STOPLISTEN` | Close the port. Silent no-op if no listener is active. |

### Behaviour

- Only one listener can be active at a time. Calling `STARTLISTEN` while a listener is already open is an error — call `STOPLISTEN` first.
- `OPTIONS` preflight requests sent by browsers for CORS are answered automatically with `200 OK` + CORS headers and **never reach user code**. The script keeps waiting in `GETREQUEST()` for the real request.
- If you call `GETREQUEST()` again without first calling `SENDRESPONSE`, the previous request is automatically closed with an empty `200 OK` so the browser does not hang. This makes the API forgiving but you should still call `SENDRESPONSE` explicitly.
- All responses include `Access-Control-Allow-Origin: *`, so an HTML page loaded with `file://` or from a different port can post to your script without any extra setup.

### Example: receive a JSON form post

```vb
STARTLISTEN 8080
PRINT "Listening on http://127.0.0.1:8080 ..."

LET json$ = GETREQUEST()
PRINT "Received: " + json$

' Parse the JSON into an array
DIM data$
LET count$ = ASARRAY(data$, json$)
PRINT "Name: " + data$("name")

SENDRESPONSE "{""status"":""ok""}"
STOPLISTEN
END
```

Matching browser-side JavaScript:

```javascript
fetch("http://127.0.0.1:8080", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ name: "Krisu", level: 99 })
})
.then(r => r.json())
.then(data => console.log(data));
```

### Example: poll loop with timeout

```vb
STARTLISTEN 8080, 2000

LET running$ = 1
WHILE running$
    LET req$ = GETREQUEST()
    IF LEN(req$) = 0 THEN
        PRINT "Idle..."
    ELSE
        PRINT "Got: " + req$
        SENDRESPONSE "ok"
        IF req$ = "quit" THEN
            LET running$ = 0
        END IF
    END IF
WEND

STOPLISTEN
END
```

### Listening on the network

Give a host as the third argument to accept connections from other computers:

```vb
STARTLISTEN 8080, 0, "*"               ' all network interfaces, no timeout
STARTLISTEN 8080, 5000, "*"            ' same, with a 5 s GETREQUEST timeout
STARTLISTEN 8080, 0, "192.168.1.10"    ' one specific address
```

`""` (empty) means the default `127.0.0.1`. `"*"` means every network interface on this computer.

**Windows needs a one-time permission.** Listening on anything other than `127.0.0.1` requires admin rights or a URL reservation. Without it, `STARTLISTEN` stops with an error that shows the exact command to run. Open a command prompt **as administrator** and run it once, for example:

```
netsh http add urlacl url=http://+:8080/ user=Everyone
```

The reservation must match the port and host exactly. After that, the program works without admin rights. To remove it later: `netsh http delete urlacl url=http://+:8080/`

**Things to know:**

- **Firewall.** Windows Firewall usually asks the first time. If that question was dismissed earlier, the port stays closed and other computers simply cannot connect — there is no error in your program.
- **A specific host is also a filter.** With `"192.168.1.10"`, only requests addressed to exactly that name are accepted; a request to `localhost` on the same port is rejected. Use `"*"` if you want everything.
- **HTTP only.** The server does not do HTTPS. For anything exposed to the internet, put a reverse proxy (e.g. Caddy, nginx) in front of it.
- **Anyone who can reach the port can send requests.** There is no authentication and no size limit on the request body. Do not open a port to the internet unless you know why, and check what `GETREQUEST()` returns before acting on it.

### Notes & limitations

- Only one request is handled at a time, sequentially. This is intentional — BazzBasic is single-threaded and aims for simple glue, not high-traffic web serving.
- `Access-Control-Allow-Origin: *` means that any web page open in a browser on a computer that can reach the server can also send requests to it. This applies to `127.0.0.1` too.
- The response is always `200 OK` with `text/plain` content type. If you need to return JSON, just put JSON text in the body — browsers can still parse it with `response.json()`. Custom status codes are not supported in this version.
- `GET` requests give you the query string (e.g. `name=Krisu&age=50`), not the URL path. Routing by path is not supported in this version.
- For outgoing HTTP calls (calling other servers), see `HTTPGET` and `HTTPPOST` above.

## Named pipes (OPENPIPE / READPIPE / CLOSEPIPE)

A named pipe is a mailbox for your program: other programs write text lines to it, and your BazzBasic program reads them one line at a time — without ever waiting. A typical use is controlling a running game or app from a command prompt.

### Commands

| Command | Description |
|---------|-------------|
| `OPENPIPE name$` | Create the pipe `\\.\pipe\<name$>` and start receiving in the background |
| `READPIPE()` | Return the next queued line, or `""` when nothing is waiting. Never blocks |
| `CLOSEPIPE` | Stop receiving and drop unread lines. Silent no-op when no pipe is open |

### Behaviour

- `OPENPIPE name$` creates `\\.\pipe\<name$>`. Leading and trailing spaces in the name are trimmed.
- Give only the name, not a path: a name containing `\`, `/`, `:` or a control character is an error.
- Only one pipe per program at a time.
- Receiving runs in the background, so the program keeps running.
- `READPIPE()` never blocks: it returns the next queued line, or `""` when nothing is queued. Empty lines are dropped, so `""` always means "no message".
- Text is read as UTF-8; a byte order mark (BOM) is detected automatically (UTF-8 BOM, UTF-16).
- `CLOSEPIPE` drops lines that were not read yet. Calling it when no pipe is open does nothing (no error).
- Each line a sender writes becomes one message.
- Several senders can write one after another.
- Security: default Windows pipe security — only the same Windows user can write to the pipe.

### Errors

The program stops with `Error at line N: ...` and one of these messages:

| Message |
|---------|
| `OPENPIPE: a pipe is already open. Call CLOSEPIPE first.` |
| `OPENPIPE: pipe name cannot be empty.` |
| `OPENPIPE: invalid pipe name "<name>". Give only the name, not a path.` |
| `OPENPIPE: pipe name "<name>" is already in use by another program.` |
| `READPIPE: no pipe open. Call OPENPIPE first.` |
| `READPIPE: pipe stopped receiving: <reason>` (a background listener failed; reported once the queue is empty) |

### Sending from outside

```
cmd:         echo hello>\\.\pipe\mygame
PowerShell:  "hello" > \\.\pipe\mygame
PowerShell:  "line A","line B" | Out-File \\.\pipe\mygame
```

- `Set-Content` and `Add-Content` do NOT work on named pipes — that is a PowerShell limitation, not a BazzBasic bug. Use `>` or `Out-File`.
- **Note:** Tested with PowerShell 7 and cmd. Windows PowerShell 5.1 may not work reliably.
- **Backslashes in BazzBasic strings:** one backslash at runtime is written `\\` in the source, so inside a `PRINT` or `SHELL` string the path is `\\\\.\\pipe\\mygame` and prints as `\\.\pipe\mygame`. In cmd or PowerShell (outside a BazzBasic string) write the path normally: `\\.\pipe\mygame`.
- **cmd gotcha:** a message ending in a digit right before `>` is read as a stream redirect (`1>` = stdout, `2>` = stderr), so the line never reaches the pipe. End the message with a non-digit.

### Example: non-blocking polling loop

```vb
[inits]
    LET msg$     = ""
    LET running$ = 1

[main]
    OPENPIPE "mygame"
    PRINT "Send commands with:  echo hello>\\\\.\\pipe\\mygame"
    WHILE running$
        msg$ = READPIPE()
        IF msg$ <> "" THEN
            PRINT "Got: "; msg$
            IF msg$ = "quit" THEN running$ = 0
        END IF
        SLEEP 10
    WEND
    CLOSEPIPE
END
```

Send `hello` and then `quit` from another command prompt while the program runs. More examples: `Examples/Pipe/pipe_test.bas` (hand-sent lines, stops on "quit"), `Examples/Pipe/pipe_ping.bas` and `Examples/Pipe/pipe_pong.bas` (two BazzBasic programs talking over pipes). Start `pipe_pong.bas` first, then run `pipe_ping.bas` in a second terminal.
