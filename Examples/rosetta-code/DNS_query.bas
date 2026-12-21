' ============================================
' BazzBasic: https://github.com/EkBass/BazzBasic
' https://rosettacode.org/wiki/DNS_query
' --------------------------------------------
' DNS query (Rosetta Code) - resolve a hostname to its IPv4 AND IPv6 addresses.
' BazzBasic has no native DNS command, so this uses DNS-over-HTTPS:
' ============================================
' Run: BazzBasic.exe "<path>/dns-query.bas" [host]
'   no argument = www.kame.net;  one argument = the host to resolve instead.

[inits]
    LET HOST# = "www.kame.net"
    LET host$ = HOST#
    IF ARGCOUNT > 0 THEN host$ = ARGS(0)
    DIM arr$
    LET fam$ = ""
    LET wantType$ = 0
    LET label$ = ""
    LET url$ = ""
    LET res$ = ""
    LET err$ = ""
    LET n$ = 0
    LET i$ = 0
    LET found$ = 0
    LET ok$ = 0

[main]
    ' two query families: A (IPv4, record type 1) and AAAA (IPv6, record type 28)
    FOR f$ = 1 TO 2
        IF f$ = 1 THEN
            fam$ = "A"
            wantType$ = 1
            label$ = "IPv4"
        ELSE
            fam$ = "AAAA"
            wantType$ = 28
            label$ = "IPv6"
        END IF
        url$ = "https://dns.google/resolve?name=" + host$ + "&type=" + fam$
        res$ = HTTPGET(url$)
        err$ = HTTPERROR
        ' a failed HTTPGET returns "" and does not stop the program by itself,
        ' but ASARRAY on "" would error - so report and exit 0 here
        IF res$ = "" THEN
            IF err$ <> "" THEN
                PRINT "error: HTTPGET " + fam$ + " query failed for " + host$ + ": " + err$
            ELSE
                PRINT "error: empty response for " + host$ + " (" + fam$ + ")"
            END IF
            END
        END IF
        ' ASARRAY merges into existing keys - start from a clean array
        DELARRAY arr$
        DIM arr$
        n$ = ASARRAY(arr$, res$)
        PRINT label$ + " addresses for " + host$ + ":"
        ' Status <> 0 (e.g. 3 = NXDOMAIN for a .invalid name) = no usable Answer
        ok$ = 1
        IF HASKEY(arr$("Status")) THEN
            IF arr$("Status") <> 0 THEN ok$ = 0
        END IF
        found$ = 0
        IF ok$ = 1 THEN
            ' list items are keyed 0,1,... and nested keys join with commas,
            ' so Answer entry i lives at the joined key "Answer,<i>,<field>"
            i$ = 0
            WHILE HASKEY(arr$("Answer," + STR(i$) + ",type"))
                IF arr$("Answer," + STR(i$) + ",type") = wantType$ THEN
                    PRINT arr$("Answer," + STR(i$) + ",data")
                    found$ = found$ + 1
                END IF
                i$ = i$ + 1
            WEND
        END IF
        IF found$ = 0 THEN
            PRINT "no " + label$ + " records for " + host$
        END IF
    NEXT
END

' Output example:
' IPv4 addresses for www.kame.net:
' 210.155.141.200
' IPv6 addresses for www.kame.net:
' 2001:2f0:0:8800::1:1
' 2001:2f0:0:8800:226:2dff:fe0b:4311