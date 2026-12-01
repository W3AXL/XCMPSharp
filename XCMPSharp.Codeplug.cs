using Serilog;

namespace xcmp
{
    public partial class XCMP
    {
        public enum CodeplugBlockIndex : UInt16
        {
            ZONE_NUMBER = 0x8001,
            CHANNEL_NUMBER = 0x8002
        }

        public enum CodeplugFieldID : UInt16
        {
            RX_FREQUENCY = 0x0001,
            TX_FREQUENCY = 0x0002,
            TA_FREQUENCY = 0x0003,
            RX_VRIS_SQUELCH = 0x0004,
            TX_VRIS_SQUELCH = 0x0005,
            TA_VRIS_SQUELCH = 0x0006,
            RX_DPL_INVERT = 0x0007,
            TX_DPL_INVERT = 0x0008,
            TA_DPL_INVERT = 0x0009,
            RX_NETWORK_ID = 0x000A,
            TX_NETWORK_ID = 0x000B,
            TA_NETWORK_ID = 0x000C,
            RX_MODE = 0x000D,
            TX_MODE = 0x000E,
            CHANNEL_ALIAS = 0x000F,
            CHANNEL_BW = 0x0010,
            USER_SELECTABLE_TA = 0x0011,
            INACTIVE_CHANNEL = 0x0012,
            TX_VRIS_DEVIATION = 0x0013,
            TA_VRIS_DEVIATION = 0x0014,
            SQUELCH_VALUE = 0x0015,
            PERSONALITY_TYPE = 0x0016,
            RX_REFERENCE_FREQ = 0x0017,
            TX_REFERENCE_FREQ = 0x0018,
            TALKAROUND_ENABLE = 0x0019,
            SLOT_ASSIGNMENT = 0x001A,
            TX_POWER_STATE = 0x001C,
            RX_VRIS_SQUELCH_TYPE = 0x001D,
            TX_VRIS_SQUELCH_TYPE = 0x001E,
            TA_VRIS_SQUELCH_TYPE = 0x001F,
            RX_DPL_CODE = 0x0020,
            TX_DPL_CODE = 0x0021,
            TA_DPL_CODE = 0x0022,
            RX_TPL_FREQUENCY = 0x0023,
            TX_TPL_FREQUENCY = 0x0024,
            TA_TPL_FREQUENCY = 0x0025,
            TX_INHIBIT_OPTIONS = 0x0026,
            TX_TIME_OUT_TIMER = 0x0027,
            TX_TIME_OUT_WARNING = 0x0028,
            TX_TIME_OUT_REKEY = 0x0029,
            EMPHASIS = 0x002A,
            PL_DPL_REQUIRED = 0x002C,
            ARS_ENABLED = 0x002D,
            PL_RX_MDC_DATA = 0x002E,
            COLOR_CODE = 0x002F,
            AFC_ENABLED = 0x0030,
            MULTI_SITE_SLOT = 0x0031,
            OPTION_BOARD_TRUNKING = 0x0032,
            TX_CONTACT_NAME = 0x0033,
            PRIVACY_ENABLE = 0x0034,
            ENHANCED_PRIVACY_KEY_ID = 0x0035,
            ASTRO_TALKGROUP_ID = 0x0036,
            CHANNEL_ALIAS_1 = 0x0037,
            ZONE_ALIAS = 0x0400,
            ZONE_ALIAS_1 = 0x0403,
        }

        public enum CodeplugRXMode : UInt16
        {
            ANALOG = 0x0001,
            MIXED = 0x0002,
            ASTRO = 0x0003
        }

        public enum CodeplugTXMode : UInt16
        {
            ANALOG = 0x0001,
            ASTRO = 0x0002
        }

        public class CodeplugReadMsg : XcmpMessage
        {
            public CodeplugReadMsg(XcmpMessage msg) : base(msg.MsgType, msg.Opcode)
            {
                // Sanity Check
                if (msg.Opcode != Opcode.CODEPLUG_READ)
                    throw new ArgumentException($"Cannot cast XCMP message with opcode {Enum.GetName(msg.Opcode)} to a CODEPLUG_READ message!");
                // Copy
                Result = msg.Result;
                Data = msg.Data;
            }
        }

        /// <summary>
        /// Query a zone field from the codeplug
        /// </summary>
        /// <param name="zoneIndex"></param>
        /// <param name="fieldId"></param>
        /// <returns></returns>
        public async Task QueryZoneField(UInt16 zoneIndex, CodeplugFieldID fieldId)
        {
            // Build the outgoing message
            XcmpMessage msg = new XcmpMessage(MsgType.REQUEST, Opcode.CODEPLUG_READ);
            msg.Data = new byte[6];
            
            Array.Copy(BitConverter.GetBytes((UInt16)CodeplugBlockIndex.ZONE_NUMBER).Reverse().ToArray(), 0, msg.Data, 0, 2);
            Array.Copy(BitConverter.GetBytes(zoneIndex).Reverse().ToArray(), 0, msg.Data, 2, 2);
            Array.Copy(BitConverter.GetBytes((UInt16)fieldId).Reverse().ToArray(), 0, msg.Data, 4, 2);

            // Send it
            await Send(msg);
        }

        /// <summary>
        /// Queries the zone at the specified index for its alias
        /// </summary>
        /// <param name="index"></param>
        public async Task QueryZoneAlias(UInt16 zoneIndex)
        {
            await QueryZoneField(zoneIndex, CodeplugFieldID.ZONE_ALIAS);
        }

        /// <summary>
        /// Query a channel field from the codeplug
        /// </summary>
        /// <param name="zoneIndex"></param>
        /// <param name="chanIndex"></param>
        /// <param name="fieldID"></param>
        /// <returns></returns>
        public async Task QueryChannelField(UInt16 zoneIndex, UInt16 chanIndex, CodeplugFieldID fieldID)
        {
            // Build the outgoing message
            XcmpMessage msg = new XcmpMessage(MsgType.REQUEST, Opcode.CODEPLUG_READ);
            
            msg.Data = new byte[10];
            Array.Copy(BitConverter.GetBytes((UInt16)CodeplugBlockIndex.ZONE_NUMBER).Reverse().ToArray(), 0, msg.Data, 0, 2);
            Array.Copy(BitConverter.GetBytes(zoneIndex).Reverse().ToArray(), 0, msg.Data, 2, 2);
            Array.Copy(BitConverter.GetBytes((UInt16)CodeplugBlockIndex.CHANNEL_NUMBER).Reverse().ToArray(), 0, msg.Data, 4, 2);
            Array.Copy(BitConverter.GetBytes(chanIndex).Reverse().ToArray(), 0, msg.Data, 6, 2);
            Array.Copy(BitConverter.GetBytes((UInt16)fieldID).Reverse().ToArray(), 0, msg.Data, 8, 2);
            
            // Send it
            await Send(msg);
        }

        /// <summary>
        /// Queries the zone at the specified index for its alias
        /// </summary>
        /// <param name="index"></param>
        public async Task QueryChannelAlias(UInt16 zoneIndex, UInt16 chanIndex)
        {
            await QueryChannelField(zoneIndex, chanIndex, CodeplugFieldID.CHANNEL_ALIAS);
        }
    }
}