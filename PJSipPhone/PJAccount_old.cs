using pj;
using SipPhones;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace PJSipPhone
{

    /// <MetaDataID>{a07b0d8a-5d2c-49a3-8a58-b4e2213ab02b}</MetaDataID>
    public class PJAccount : Account
    {
        public PJAccount(SipPhone sipPhone)
        {
            this.SipPhone = sipPhone;
        }

        public SipPhone SipPhone { get; }


        public override void onIncomingCall(OnIncomingCallParam prm)
        {
#if DEBUG
            Console.WriteLine("Incoming call received!");
#endif


            // Create a new call instance using the incoming call ID
            this.SipPhone.CurrentIncomeCall = new PJCall(SipPhone, this, call_id:  prm.callId);





            //MyCall call = new MyCall(this, prm.callId);
            //CallOpParam callParam = new CallOpParam();
            //callParam.statusCode = pjsip_status_code.PJSIP_SC_OK;

            //try
            //{
            //    call.answer(callParam);
            //    Console.WriteLine("Call answered.");
            //}
            //catch (Exception ex)
            //{
            //    Console.WriteLine("Failed to answer call: " + ex.Message);
            //}
        }

        public override void onRegState(OnRegStateParam prm)
        {
            //// Handle registration state changes
            //Console.WriteLine($"Registration state changed: {prm.code} - {prm.reason}");


            //AccountInfo ai = getInfo();

            //MessageBox.Show($"[onRegState] Registration state changed: Active = {ai.regIsActive} and Accountid = {ai.id}");


        }
    }
}
