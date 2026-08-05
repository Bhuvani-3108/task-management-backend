namespace DigiTask.Infrastructure.Helpers
{
    public static class EmailTemplateHelper
    {
        public static string GetTaskAssignedTemplate(
            string assignerName,
            string taskName,
            string priority,
            DateTime dueDate,
            string taskUrl,
            string assignMessage)
        {
            return $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset='UTF-8'>
                </head>

                <body style='margin:0;padding:0;background:#f5f5f5;font-family:Segoe UI,Arial,sans-serif;'>

                <table width='100%' cellpadding='20' cellspacing='0'>
                <tr>
                <td align='center'>

                <table width='650'
                       cellpadding='0'
                       cellspacing='0'
                       style='background:white;
                              border-radius:10px;
                              overflow:hidden;
                              box-shadow:0 2px 8px rgba(0,0,0,.1);'>

                <tr>
                <td style='background:#0b1537;
                           color:white;
                           padding:20px;
                           font-size:24px;
                           font-weight:bold;
                           text-align:center;'>

                DigiTask

                </td>
                </tr>

                <tr>
                <td style='padding:35px;'>

                <h2 style='margin-top:0;color:#222;'>{taskName}</h2>

               <p style='font-size:16px;color:#444;line-height:1.6'>
                        <b>{assignerName}</b> {assignMessage}
               </p>

                <hr style='border:none;border-top:1px solid #e5e5e5;margin:25px 0;'>

                <table cellpadding='8' cellspacing='0' width='100%'>

                <tr>
                <td><b>Priority</b></td>
                <td>{priority}</td>
                </tr>

                <tr>
                <td><b>Due Date</b></td>
                <td>{dueDate:dd MMM yyyy}</td>
                </tr>

                </table>

                <br>

                <table cellpadding='0' cellspacing='0'>
                <tr>
                <td bgcolor='#0b1537'
                    style='border-radius:5px;'>

                <a href='{taskUrl}'
                style='
                display:inline-block;
                padding:14px 28px;
                color:#ffffff;
                font-weight:bold;
                text-decoration:none;
                font-size:15px;'>

                View Task

                </a>

                </td>
                </tr>
                </table>

                <br><br>

                <p style='font-size:13px;color:#777;'>

                If the button doesn't work, copy and paste the following URL into your browser.

                </p>

                <p>

                <a href='{taskUrl}'>{taskUrl}</a>

                </p>

                <hr style='border:none;border-top:1px solid #e5e5e5;margin:30px 0;'>

                <p style='font-size:13px;color:#888;'>

                Regards,<br>

                <b>DigiTask Team</b>

                </p>

                </td>
                </tr>

                </table>

                </td>
                </tr>
                </table>

                </body>
                </html>";
        }



        public static string GetStatusUpdatedTemplate(
            string updatedBy,
            string title,
            string oldStatus,
            string newStatus,
            string taskUrl,
            string updateMessage)
        {
            return $@"
    <!DOCTYPE html>
    <html>
    <head>
        <meta charset='UTF-8'>
    </head>

    <body style='margin:0;padding:0;background:#f5f5f5;font-family:Segoe UI,Arial,sans-serif;'>

    <table width='100%' cellpadding='20' cellspacing='0'>
    <tr>
    <td align='center'>

    <table width='650'
           cellpadding='0'
           cellspacing='0'
           style='background:white;
                  border-radius:10px;
                  overflow:hidden;
                  box-shadow:0 2px 8px rgba(0,0,0,.1);'>

    <tr>
    <td style='background:#0b1537;
               color:white;
               padding:20px;
               font-size:24px;
               font-weight:bold;
               text-align:center;'>

    DigiTask

    </td>
    </tr>

    <tr>
    <td style='padding:35px;'>

    <h2 style='margin-top:0;color:#222;'>{title}</h2>

    <p style='font-size:16px;color:#444;line-height:1.6'>
        <b>{updatedBy}</b> {updateMessage}
    </p>

    <hr style='border:none;border-top:1px solid #e5e5e5;margin:25px 0;'>

    <table cellpadding='8' cellspacing='0' width='100%'>

    <tr>
        <td><b>Status</b></td>
        <td>{oldStatus} → {newStatus}</td>
    </tr>

    </table>

    <br>

    <table cellpadding='0' cellspacing='0'>
    <tr>
    <td bgcolor='#0b1537'
        style='border-radius:5px;'>

    <a href='{taskUrl}'
       style='
       display:inline-block;
       padding:14px 28px;
       color:#ffffff;
       font-weight:bold;
       text-decoration:none;
       font-size:15px;'>

    View Task

    </a>

    </td>
    </tr>
    </table>

    <br><br>

    <p style='font-size:13px;color:#777;'>

    If the button doesn't work, copy and paste the following URL into your browser.

    </p>

    <p>

    <a href='{taskUrl}'>{taskUrl}</a>

    </p>

    <hr style='border:none;border-top:1px solid #e5e5e5;margin:30px 0;'>

    <p style='font-size:13px;color:#888;'>

    Regards,<br>

    <b>DigiTask Team</b>

    </p>

    </td>
    </tr>

    </table>

    </td>
    </tr>
    </table>

    </body>
    </html>";
        }
    }

    }