' BazzBot 0.5 - one command per run. Use one process per configuration.
' Discord IDs are decimal strings. Never convert a full ID to a number.
DEF FN ValidId$(s$)
    IF LEN(s$) < 1 OR LEN(s$) > 20 THEN RETURN FALSE
    FOR i$ = 1 TO LEN(s$)
        IF NOT BETWEEN(ASC(s$, i$), 48, 57) THEN RETURN FALSE
    NEXT
    RETURN TRUE
END DEF

DEF FN Older$(a$, b$)
    IF LEN(a$) <> LEN(b$) THEN RETURN LEN(a$) < LEN(b$)
    FOR i$ = 1 TO LEN(a$)
        IF ASC(a$, i$) <> ASC(b$, i$) THEN RETURN ASC(a$, i$) < ASC(b$, i$)
    NEXT
    RETURN FALSE
END DEF

' Gregorian calendar day number, counting March as month zero.
DEF FN DayNumber$(date$)
    LET y$ = VAL(LEFT(date$, 4)), m$ = VAL(MID(date$, 5, 2))
    IF m$ < 3 THEN
        y$ -= 1
        m$ += 12
    END IF
    RETURN 365 * y$ + INT(y$ / 4) - INT(y$ / 100) + INT(y$ / 400) +
        INT((153 * (m$ - 3) + 2) / 5) + VAL(RIGHT(date$, 2))
END DEF

' Discord message timestamps are UTC. The local clock offset is applied separately.
DEF FN Seconds$(iso$)
    LET date$ = LEFT(iso$, 4) + MID(iso$, 6, 2) + MID(iso$, 9, 2)
    RETURN (FN DayNumber$(date$) - FN DayNumber$("19700101")) * 86400 +
        VAL(MID(iso$, 12, 2)) * 3600 + VAL(MID(iso$, 15, 2)) * 60 + VAL(MID(iso$, 18, 2))
END DEF

[inits]
    LET journal$, localTime$, offset$, now$, lines$, line$, record$, userKey$, slot$
    LET active$, days$, reason$, hidden$, sentAt$
    DIM entries$, event$, starts$, ends$, previous$, lastBan$, change$
    LET cmd$, arg$, root$, bot$, channel$, url$, historyPath$, history$ = ""
    LET path$, content$, body$, target$ = "", raw$, count$, row$, idx$, id$
    LET cursorPath$, cursor$ = "", nextCursor$ = "", before$ = "", query$
    LET finished$ = FALSE, output$ = "", eligible$, records$
    LET today$ = TIME("yyyyMMdd"), keep$ = 30, stamp$, archive$, ledger$, name$
    LET removed$ = 0, prefix$, filesCount$, nonce$, error$ = "CONFIG_DIR_MISSING"
    LET maxDepth$ = 10, depth$, current$, chain$, pageRow$, key$, msg$, parent$
    LET pendingCount$ = 0, blocked$ = FALSE, json$
    DIM cache$, parents$, tried$, pending$
    DIM cfg$, env$, headers$, data$, item$, payload$, files$, result$

[main]
    IF ARGCOUNT = 0 THEN GOTO [help]
    cmd$ = ARGS(0)
    IF cmd$ = "--help" THEN GOTO [help]
    IF cmd$ = "--ban" THEN
        IF ARGCOUNT <> 4 THEN GOTO [usage]
        arg$ = ARGS(1)
    ELSEIF cmd$ = "--inbox" OR cmd$ = "--clean" OR cmd$ = "--banlist" THEN
        IF ARGCOUNT <> 1 THEN GOTO [usage]
    ELSE
        IF cmd$ <> "--reply" AND cmd$ <> "--post" AND cmd$ <> "--ack" AND cmd$ <> "--unban" THEN GOTO [usage]
        IF ARGCOUNT <> 2 THEN GOTO [usage]
        arg$ = ARGS(1)
    END IF

    root$ = TRIM(SHELL("echo %LOCALAPPDATA%"))
    IF root$ = "" OR root$ = "%LOCALAPPDATA%" THEN GOTO [fail]
    root$ += "/BazzBot/"
    IF NOT FILEEXISTS(root$ + "config.ini") THEN
        ' Only test for a directory on the error path. Never print its location.
        IF TRIM(SHELL("if exist \"%LOCALAPPDATA%\\BazzBot\\.\" echo OK")) = "OK" THEN
            error$ = "CONFIG_FILE_MISSING"
        END IF
        GOTO [fail]
    END IF
    error$ = "CONFIG_INVALID"
    LET cfg$ = FILEREAD(root$ + "config.ini")
    IF NOT HASKEY(cfg$("BOT_ID")) OR NOT HASKEY(cfg$("CHANNEL_ID")) THEN GOTO [fail]
    bot$ = cfg$("BOT_ID")
    channel$ = cfg$("CHANNEL_ID")
    IF NOT FN ValidId$(bot$) OR NOT FN ValidId$(channel$) THEN GOTO [fail]
    IF HASKEY(cfg$("KEEP_DAYS")) THEN
        IF NOT FN ValidId$(cfg$("KEEP_DAYS")) THEN GOTO [fail]
        keep$ = VAL(cfg$("KEEP_DAYS"))
        IF NOT BETWEEN(keep$, 1, 3650) THEN GOTO [fail]
    END IF
    IF HASKEY(cfg$("CONTEXT_DEPTH")) THEN
        IF NOT FN ValidId$(cfg$("CONTEXT_DEPTH")) THEN GOTO [fail]
        maxDepth$ = VAL(cfg$("CONTEXT_DEPTH"))
        IF NOT BETWEEN(maxDepth$, 0, 100) THEN GOTO [fail]
    END IF
    GOSUB [sub:loadBans]
    IF cmd$ = "--ban" OR cmd$ = "--unban" OR cmd$ = "--banlist" THEN GOTO [moderate]
    url$ = "https://discord.com/api/v10/channels/" + channel$ + "/messages"
    historyPath$ = root$ + "replied-" + channel$ + ".txt"
    cursorPath$ = root$ + "cursor-" + channel$ + ".txt"
    ledger$ = root$ + "sent-" + channel$ + ".txt"
    prefix$ = "bb-" + channel$ + "-"
    IF FILEEXISTS(historyPath$) THEN history$ = FILEREAD(historyPath$)
    IF cmd$ = "--clean" THEN
        GOSUB [sub:clean]
        PRINT "{\"success\":true,\"removed\":"; removed$; "}"
        END
    END IF

    IF cmd$ = "--ack" THEN
        target$ = arg$
    ELSEIF cmd$ <> "--inbox" THEN
        ' Only plain filenames in the local outbox. No arbitrary paths.
        IF RIGHT(arg$, 3) <> ".md" OR LEN(arg$) < 4 THEN GOTO [usage]
        FOR idx$ = 1 TO LEN(arg$) - 3
            IF NOT INSTR("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_-", MID(arg$, idx$, 1)) THEN GOTO [usage]
        NEXT
        IF cmd$ = "--reply" THEN target$ = LEFT(arg$, LEN(arg$) - 3)
        path$ = root$ + "outbox/" + arg$
    END IF
    IF cmd$ = "--reply" OR cmd$ = "--ack" THEN
        IF NOT FN ValidId$(target$) THEN GOTO [usage]
        error$ = "ALREADY_HANDLED"
        IF INSTR(history$, "|" + target$ + "|") THEN GOTO [fail]
    END IF
    IF cmd$ = "--reply" OR cmd$ = "--post" THEN
        error$ = "FILE_NOT_FOUND"
        IF NOT FILEEXISTS(path$) THEN GOTO [fail]
        content$ = FILEREAD(path$)
        error$ = "EMPTY_MESSAGE"
        IF TRIM(content$) = "" THEN GOTO [fail]
        IF LEN(content$) > 2000 THEN
            PRINT "{\"success\":false,\"error\":\"MESSAGE_TOO_LONG\",\"length\":"; LEN(content$); ",\"limit\":2000}"
            END
        END IF
    END IF

    error$ = "TOKEN_MISSING"
    IF NOT FILEEXISTS(root$ + ".env") THEN GOTO [fail]
    LET env$ = FILEREAD(root$ + ".env")
    IF NOT HASKEY(env$("DISCORD_BOT_TOKEN")) THEN GOTO [fail]
    IF TRIM(env$("DISCORD_BOT_TOKEN")) = "" THEN GOTO [fail]
    headers$("Authorization") = "Bot " + TRIM(env$("DISCORD_BOT_TOKEN"))
    headers$("User-Agent") = "DiscordBot (https://ekbass.github.io/BazzBasic/, 0.5)"
    IF cmd$ = "--inbox" THEN GOTO [inbox]
    IF target$ <> "" THEN
        ' Check the actual message again before acknowledging or sending.
        query$ = url$ + "/" + target$
        GOSUB [sub:get]
        error$ = "NOT_A_MENTION"
        IF NOT HASKEY(data$("id")) THEN GOTO [fail]
        IF NOT SAME(data$("id"), target$) THEN GOTO [fail]
        ' Wrap a single message in a list for the shared mention filter.
        DELARRAY data$ : DIM data$
        count$ = ASARRAY(data$, "[" + raw$ + "]")
        row$ = 0
        GOSUB [sub:filter]
        IF NOT eligible$ THEN GOTO [fail]
        IF cmd$ = "--ack" THEN
            GOSUB [sub:mark]
            PRINT "{\"success\":true}"
            END
        END IF
    END IF
    GOTO [send]

[inbox]
    ' First run covers the newest page. Later scans walk back to the
    ' oldest outstanding mention, including it even after a busy interval.
    GOSUB [sub:clean]
    IF FILEEXISTS(cursorPath$) THEN
        cursor$ = TRIM(FILEREAD(cursorPath$))
        error$ = "INVALID_CURSOR"
        IF NOT FN ValidId$(cursor$) THEN GOTO [fail]
    END IF
    WHILE NOT finished$
        query$ = url$ + "?limit=100"
        IF before$ <> "" THEN query$ += "&before=" + before$
        GOSUB [sub:get]
        error$ = "EXPECTED_LIST"
        IF LEFT(raw$, 1) <> "[" THEN GOTO [fail]
        GOSUB [sub:cachePage]
        row$ = 0
        WHILE HASKEY(data$(row$, "id"))
            id$ = data$(row$, "id")
            error$ = "INVALID_PAGE"
            IF NOT FN ValidId$(id$) THEN GOTO [fail]
            IF before$ <> "" THEN
                IF NOT FN Older$(id$, before$) THEN GOTO [fail]
            END IF
            IF cursor$ <> "" THEN
                IF FN Older$(id$, cursor$) THEN
                    finished$ = TRUE
                    EXIT WHILE
                END IF
            END IF
            before$ = id$
            IF nextCursor$ = "" THEN nextCursor$ = id$
            GOSUB [sub:filter]
            IF eligible$ AND NOT INSTR(history$, "|" + id$ + "|") THEN
                IF NOT HASKEY(cache$(id$)) THEN GOTO [fail]
                pending$(pendingCount$) = id$
                pendingCount$ += 1
                nextCursor$ = id$
            END IF
            row$ += 1
        WEND
        IF row$ < 100 OR cursor$ = "" THEN finished$ = TRUE
    WEND
    ' Resolve only after pagination, so later pages can supply older turns.
    idx$ = 0
    WHILE idx$ < pendingCount$
        id$ = pending$(idx$)
        GOSUB [sub:context]
        json$ = cache$(id$)
        IF output$ <> "" THEN output$ += ","
        output$ += LEFT(json$, LEN(json$) - 1) + ",\"context\":[" + chain$ + "]}"
        idx$ += 1
    WEND
    ' Remember an empty first scan too, even if the next batch exceeds 100.
    IF cursor$ = "" AND nextCursor$ = "" THEN nextCursor$ = "0"
    IF nextCursor$ <> "" AND NOT SAME(nextCursor$, cursor$) THEN FILEWRITE cursorPath$, nextCursor$
    PRINT "["; output$; "]"
END

[sub:loadBans]
    ' A local, append-only journal also serves as the administrator's log.
    ' Rebuild the active set and previous intervals for late-arriving messages.
    journal$ = root$ + "moderation-" + channel$ + ".jsonl"
    localTime$ = TIME("yyyy-MM-dd'T'HH':'mm':'sszzz")
    offset$ = VAL(MID(localTime$, 21, 2)) * 3600 + VAL(RIGHT(localTime$, 2)) * 60
    IF MID(localTime$, 20, 1) = "-" THEN offset$ = -offset$
    now$ = FN Seconds$(localTime$) - offset$
    IF NOT FILEEXISTS(journal$) THEN RETURN
    error$ = "INVALID_MODERATION_LOG"
    lines$ = SPLIT(entries$, FILEREAD(journal$), "\n")
    line$ = 0
    WHILE line$ < lines$
        record$ = TRIM(entries$(line$))
        IF record$ <> "" THEN
            DELARRAY event$ : DIM event$
            count$ = ASARRAY(event$, record$)
            IF NOT HASKEY(event$("author_id")) OR NOT HASKEY(event$("action")) THEN GOTO [fail]
            IF NOT HASKEY(event$("created_unix")) THEN GOTO [fail]
            userKey$ = "u" + event$("author_id")
            IF event$("action") = "ban" THEN
                IF NOT HASKEY(event$("expires")) THEN GOTO [fail]
                starts$(line$) = event$("created_unix")
                ends$(line$) = event$("expires")
                IF SAME(ends$(line$), "forever") THEN ends$(line$) = 1000000000000000
                previous$(line$) = -1
                IF HASKEY(lastBan$(userKey$)) THEN previous$(line$) = lastBan$(userKey$)
                lastBan$(userKey$) = line$
            ELSEIF event$("action") = "unban" THEN
                IF NOT HASKEY(lastBan$(userKey$)) THEN GOTO [fail]
                slot$ = lastBan$(userKey$)
                ends$(slot$) = MIN(ends$(slot$), event$("created_unix"))
            ELSE
                GOTO [fail]
            END IF
        END IF
        line$ += 1
    WEND
RETURN

[moderate]
    IF cmd$ = "--banlist" THEN
        idx$ = 0
        WHILE idx$ < LEN(lastBan$())
            userKey$ = ARRKEY(lastBan$(), idx$)
            slot$ = lastBan$(userKey$)
            IF ends$(slot$) > now$ THEN
                IF output$ <> "" THEN output$ += ","
                output$ += TRIM(entries$(slot$))
            END IF
            idx$ += 1
        WEND
        PRINT "["; output$; "]"
        END
    END IF

    error$ = "INVALID_USER"
    IF NOT FN ValidId$(arg$) OR LEFT(arg$, 1) = "0" OR SAME(arg$, bot$) THEN GOTO [fail]
    userKey$ = "u" + arg$
    active$ = FALSE
    IF HASKEY(lastBan$(userKey$)) THEN active$ = ends$(lastBan$(userKey$)) > now$
    change$("author_id") = arg$
    change$("created") = localTime$
    change$("created_unix") = now$
    IF cmd$ = "--ban" THEN
        error$ = "ALREADY_BANNED"
        IF active$ THEN GOTO [fail]
        days$ = ARGS(2)
        reason$ = TRIM(ARGS(3))
        error$ = "REASON_REQUIRED"
        IF reason$ = "" THEN GOTO [fail]
        change$("action") = "ban"
        change$("reason") = reason$
        IF days$ = "forever" THEN
            change$("days") = "forever"
            change$("expires") = "forever"
        ELSE
            error$ = "INVALID_DURATION"
            IF NOT FN ValidId$(days$) OR LEN(days$) > 7 THEN GOTO [fail]
            IF VAL(days$) < 1 THEN GOTO [fail]
            change$("days") = VAL(days$)
            change$("expires") = now$ + VAL(days$) * 86400
        END IF
    ELSE
        error$ = "NOT_BANNED"
        IF NOT active$ THEN GOTO [fail]
        change$("action") = "unban"
    END IF
    record$ = ASJSON(change$)
    FILEAPPEND journal$, record$ + "\n"
    PRINT "{\"success\":true,\"report_to_admin\":true,\"event\":"; record$; "}"
END

[sub:checkBan]
    ' Use message creation time as well as current status. An old message
    ' from a previous ban must not surface after an expiry or manual unban.
    hidden$ = FALSE
    IF NOT HASKEY(data$(key$, "author", "id")) THEN RETURN
    userKey$ = "u" + data$(key$, "author", "id")
    IF NOT HASKEY(lastBan$(userKey$)) THEN RETURN
    slot$ = lastBan$(userKey$)
    hidden$ = TRUE
    IF ends$(slot$) > now$ THEN RETURN
    IF NOT HASKEY(data$(key$, "timestamp")) THEN RETURN
    sentAt$ = FN Seconds$(data$(key$, "timestamp"))
    WHILE slot$ >= 0
        IF sentAt$ >= starts$(slot$) AND sentAt$ < ends$(slot$) THEN EXIT WHILE
        slot$ = previous$(slot$)
    WEND
    IF slot$ < 0 THEN hidden$ = FALSE
RETURN

[sub:cachePage]
    ' Cache the whole page before following references. A parent can be
    ' below the scan cursor or belong to an already handled conversation.
    pageRow$ = 0
    WHILE HASKEY(data$(pageRow$, "id"))
        key$ = STR(pageRow$)
        GOSUB [sub:cacheOne]
        key$ += ",referenced_message"
        IF HASKEY(data$(key$, "id")) THEN
            IF HASKEY(data$(key$, "channel_id")) THEN GOSUB [sub:cacheOne]
        END IF
        pageRow$ += 1
    WEND
RETURN

[sub:cacheOne]
    msg$ = data$(key$, "id")
    IF NOT FN ValidId$(msg$) THEN RETURN
    IF HASKEY(data$(key$, "channel_id")) THEN
        IF NOT SAME(data$(key$, "channel_id"), channel$) THEN RETURN
    END IF
    IF NOT HASKEY(data$(key$, "author", "id")) THEN RETURN
    IF NOT HASKEY(data$(key$, "author", "username")) THEN RETURN
    IF NOT HASKEY(data$(key$, "content")) THEN RETURN
    GOSUB [sub:checkBan]
    IF hidden$ THEN
        tried$(msg$) = TRUE
        RETURN
    END IF
    item$("author_id") = data$(key$, "author", "id")
    item$("id") = msg$
    item$("author") = data$(key$, "author", "username")
    item$("content") = data$(key$, "content")
    cache$(msg$) = ASJSON(item$)
    ' Only Discord REPLY messages link to a previous turn. A forwarded
    ' message or a thread starter must not pull in a different conversation.
    IF NOT HASKEY(data$(key$, "type")) THEN RETURN
    IF data$(key$, "type") <> 19 THEN RETURN
    IF NOT HASKEY(data$(key$, "message_reference", "message_id")) THEN RETURN
    IF HASKEY(data$(key$, "message_reference", "channel_id")) THEN
        IF NOT SAME(data$(key$, "message_reference", "channel_id"), channel$) THEN RETURN
    END IF
    parent$ = data$(key$, "message_reference", "message_id")
    IF NOT FN ValidId$(parent$) THEN RETURN
    IF FN Older$(parent$, msg$) THEN parents$(msg$) = parent$
RETURN

[sub:context]
    chain$ = ""
    current$ = id$
    depth$ = 0
    WHILE depth$ < maxDepth$
        IF NOT HASKEY(parents$(current$)) THEN EXIT WHILE
        current$ = parents$(current$)
        IF NOT HASKEY(cache$(current$)) THEN GOSUB [sub:fetchParent]
        IF NOT HASKEY(cache$(current$)) THEN EXIT WHILE
        ' Prepend each older turn so the agent reads the dialogue in order.
        IF chain$ <> "" THEN chain$ = "," + chain$
        chain$ = cache$(current$) + chain$
        depth$ += 1
    WEND
RETURN

[sub:fetchParent]
    ' A missing ancestor ends just this branch. Never retry a failed ID
    ' during this run. Stop optional requests on network or rate-limit errors.
    IF blocked$ OR HASKEY(tried$(current$)) THEN RETURN
    tried$(current$) = TRUE
    raw$ = HTTPGET(url$ + "/" + current$, headers$, 20)
    IF HTTPERROR <> "" THEN
        blocked$ = TRUE
        RETURN
    END IF
    IF LEFT(TRIM(raw$), 1) <> "{" THEN RETURN
    DELARRAY data$ : DIM data$
    count$ = ASARRAY(data$, "[" + raw$ + "]")
    IF HASKEY(data$(0, "retry_after")) THEN blocked$ = TRUE
    IF NOT HASKEY(data$(0, "id")) THEN RETURN
    IF NOT SAME(data$(0, "id"), current$) THEN RETURN
    IF NOT HASKEY(data$(0, "channel_id")) THEN RETURN
    IF NOT SAME(data$(0, "channel_id"), channel$) THEN RETURN
    GOSUB [sub:cachePage]
RETURN

[sub:filter]
    eligible$ = FALSE
    IF NOT HASKEY(data$(row$, "author", "id")) THEN RETURN
    IF SAME(data$(row$, "author", "id"), bot$) THEN RETURN
    IF HASKEY(data$(row$, "author", "bot")) THEN
        IF data$(row$, "author", "bot") THEN RETURN
    END IF
    IF HASKEY(data$(row$, "webhook_id")) THEN RETURN
    idx$ = 0
    WHILE HASKEY(data$(row$, "mentions", idx$, "id"))
        IF SAME(data$(row$, "mentions", idx$, "id"), bot$) THEN
            key$ = STR(row$)
            GOSUB [sub:checkBan]
            IF hidden$ THEN
                IF cmd$ = "--inbox" THEN
                    IF NOT INSTR(history$, "|" + id$ + "|") THEN FILEAPPEND historyPath$, "|" + id$ + "|\n"
                END IF
                IF cmd$ = "--reply" THEN error$ = "USER_BANNED"
                EXIT WHILE
            END IF
            eligible$ = TRUE
            EXIT WHILE
        END IF
        idx$ += 1
    WEND
RETURN

[sub:get]
    raw$ = HTTPGET(query$, headers$, 20)
    error$ = "NETWORK"
    IF HTTPERROR <> "" THEN GOTO [fail]
    raw$ = TRIM(raw$)
    error$ = "INVALID_RESPONSE"
    IF LEFT(raw$, 1) <> "[" AND LEFT(raw$, 1) <> "{" THEN GOTO [fail]
    DELARRAY data$ : DIM data$
    count$ = ASARRAY(data$, raw$)
    IF HASKEY(data$("code")) THEN
        PRINT "{\"success\":false,\"error\":\"DISCORD\",\"code\":"; data$("code"); "}"
        END
    END IF
RETURN

[send]
    ' ASJSON escapes quotes, Markdown code, Unicode and line breaks.
    payload$("content") = content$
    nonce$ = SRAND(22)
    IF target$ <> "" THEN
        payload$("message_reference", "message_id") = target$
        nonce$ = target$
    END IF
    payload$("nonce") = nonce$
    body$ = ASJSON(payload$)
    body$ = LEFT(body$, LEN(body$) - 1) +
        ",\"allowed_mentions\":{\"parse\":[],\"replied_user\":false},\"enforce_nonce\":true}"
    headers$("Content-Type") = "application/json"
    raw$ = HTTPPOST(url$, body$, headers$, 20)
    error$ = "SEND_UNCERTAIN"
    IF HTTPERROR <> "" THEN GOTO [fail]
    IF LEFT(TRIM(raw$), 1) <> "{" THEN GOTO [fail]
    count$ = ASARRAY(result$, raw$)
    IF HASKEY(result$("code")) THEN
        PRINT "{\"success\":false,\"error\":\"DISCORD\",\"code\":"; result$("code"); "}"
        END
    END IF
    IF NOT HASKEY(result$("id")) OR NOT HASKEY(result$("channel_id")) THEN GOTO [fail]
    IF NOT SAME(result$("channel_id"), channel$) THEN GOTO [fail]
    IF NOT HASKEY(result$("author", "id")) THEN GOTO [fail]
    IF NOT SAME(result$("author", "id"), bot$) THEN GOTO [fail]
    id$ = result$("id")
    IF NOT FN ValidId$(id$) THEN GOTO [fail]
    IF target$ <> "" THEN
        IF NOT HASKEY(result$("message_reference", "message_id")) THEN GOTO [fail]
        IF NOT SAME(result$("message_reference", "message_id"), target$) THEN GOTO [fail]
        GOSUB [sub:mark]
    END IF

    ' File names use the confirmed outbound ID so two posts never collide.
    name$ = prefix$ + today$ + "-" + id$ + ".md"
    archive$ = root$ + "sent/" + name$
    error$ = "SENT_ARCHIVE_FAILED"
    IF FILEEXISTS(archive$) THEN GOTO [fail]
    FILEWRITE archive$, content$
    IF NOT SAME(FILEREAD(archive$), content$) THEN GOTO [fail]
    FILEAPPEND ledger$, "|" + name$ + "|" + SHA256(content$) + "|\n"
    ' Keep a concurrently edited draft.
    IF FILEEXISTS(path$) THEN
        IF SAME(FILEREAD(path$), content$) THEN FILEDELETE path$
    END IF
    PRINT "{\"success\":true,\"id\":\""; id$; "\",\"archive\":\""; name$; "\"}"
END

[sub:mark]
    FILEAPPEND historyPath$, "|" + target$ + "|\n"
RETURN

[sub:clean]
    ' Only remove our own verified, unchanged copies. Keep receipts separate.
    IF NOT FILEEXISTS(ledger$) THEN RETURN
    records$ = FILEREAD(ledger$)
    filesCount$ = FILELIST(files$, root$ + "sent", prefix$ + "*.md")
    IF filesCount$ = 0 THEN RETURN
    FOR idx$ = 0 TO filesCount$ - 1
        name$ = files$(idx$)
        stamp$ = MID(name$, LEN(prefix$) + 1, 8)
        IF LEN(stamp$) = 8 AND FN ValidId$(stamp$) THEN
            IF FN DayNumber$(today$) - FN DayNumber$(stamp$) >= keep$ THEN
                archive$ = root$ + "sent/" + name$
                IF INSTR(records$, "|" + name$ + "|" + SHA256(FILEREAD(archive$)) + "|") THEN
                    FILEDELETE archive$
                    removed$ += 1
                END IF
            END IF
        END IF
    NEXT
RETURN

[usage]
    error$ = "USAGE"
[fail]
    IF error$ = "CONFIG_DIR_MISSING" THEN
        PRINT "{\"success\":false,\"error\":\"CONFIG_DIR_MISSING\",\"hint\":\"Check LOCALAPPDATA and the BazzBot directory in this environment.\"}"
        END
    END IF
    PRINT "{\"success\":false,\"error\":\""; error$; "\"}"
END

[help]
    PRINT "BazzBot 0.5   --inbox | --reply ID.md | --post NAME.md | --ack ID | --clean | --help"
    PRINT "--ban USER_ID DAYS|forever \"reason\" | --unban USER_ID | --banlist"
    PRINT "Local files: %LOCALAPPDATA%/BazzBot/ (config.ini, .env, outbox/, sent/)"
END
