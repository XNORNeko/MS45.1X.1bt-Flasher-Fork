using System;
using System.Collections.Generic;
using System.Globalization;

namespace MS45_Flasher
{
    //English names. A code that is missing here shows the German text of the SGBD.
    public static class FaultTexts
    {
        public static readonly Dictionary<int, string> Faults = Parse(@"
2712 DMTL valve: control
2715 O2 sensor heater before cat bank 2: control
2716 O2 sensor heater after cat bank 1: control
2717 O2 sensor heater after cat bank 2: control
2718 Crankshaft sensor: reference mark
2719 Crankshaft sensor: period
271A O2 sensor before cat bank 1: signal
271C O2 sensor after cat bank 1: signal
271D O2 sensor heater before cat bank 1: control
271F O2 sensor aging bank 1: period
2720 O2 sensor aging bank 1: switching time
2721 O2 sensor aging after cat bank 1
2722 O2 sensor before cat bank 2: signal
2724 O2 sensor after cat bank 2: signal
2725 O2 sensor aging bank 2: period
2726 O2 sensor aging bank 2: switching time
2727 O2 sensor aging after cat bank 2
2734 Throttle position sensor 1: does not match the air mass meter
2735 Throttle position sensor 2: does not match the air mass meter
2737 EWS 3.3 tamper protection
2738 Catalyst efficiency bank 1
273B Catalyst efficiency bank 1 (NOx sensor)
273C Catalyst efficiency bank 2 (NOx sensor)
273D Catalyst efficiency bank 2
2740 Pedal sensor 1: supply voltage
2741 Pedal sensor 2: supply voltage
2742 Misfire cylinder 1
2743 Misfire cylinder 5
2744 Misfire cylinder 3
2745 Misfire cylinder 6
2746 Misfire cylinder 2
2747 Misfire cylinder 4
274E Misfire on several cylinders
2750 Throttle: sticks for a short time
2751 Throttle: stuck
2752 Throttle: moves too slowly
2753 Ignition coil cylinder 1
2754 Ignition coil cylinder 5
2755 Ignition coil cylinder 3
2756 Ignition coil cylinder 6
2757 Ignition coil cylinder 2
2758 Ignition coil cylinder 4
2760 Secondary air system
2761 Secondary air system
2762 Secondary air valve
2764 Secondary air pump relay: control
2765 Secondary air valve: control
2766 Intake camshaft sensor: signal length
2767 Exhaust camshaft sensor: signal length
2768 Intake camshaft sensor: phase position
276C Exhaust camshaft sensor: phase position
276D Fuel tank venting: function check
2770 Secondary air mass meter
2772 Fuel tank vent valve: control
2774 Engine off time
2777 DME self test: AD converter
2778 Clutch switch
2779 DME self test: RAM
2783 Air mass meter
2786 Throttle position sensor 1
2787 Throttle position sensor 2
2788 Vehicle speed
278B Coolant temperature sensor
278C Intake air temperature sensor
278D Radiator outlet temperature sensor
278F Alternator: low excitation
2790 Radiator outlet temperature: not plausible
2794 Throttle actuator
2796 Throttle: learned values wrong
279B Electric thermostat: mechanical
279C Electric thermostat: control
279D Engine fan: control
279E Exhaust flap: control
27A0 E-box fan: control
27A1 Throttle: start check
27A4 EWS 3.3 to DME connection
27A5 Throttle: has to learn again
27A6 Injector cylinder 1
27A7 Injector cylinder 5
27A8 Injector cylinder 3
27A9 Injector cylinder 6
27AA Injector cylinder 2
27AB Injector cylinder 4
27B2 Brake light switch: signal
27B4 Ambient pressure sensor
27B5 Intake VANOS bank 1: control
27B7 Fuel pump relay: control
27B9 O2 sensor before cat bank 1: voltage swing
27BA O2 sensor before cat bank 2: voltage swing
27BD Exhaust VANOS bank 1: control
27C2 A/C compressor: control
27C3 Thermal oil level sensor
27C4 Main relay
27C5 Brake light test switch: signal
27C7 Main relay: switching delay
27CA DMTL pump motor: control
27CC DMTL: leak
27CD DMTL: module fault
27CF Ignition cylinder 1
27D0 Ignition cylinder 5
27D1 Ignition cylinder 3
27D2 Ignition cylinder 6
27D3 Ignition cylinder 2
27D4 Ignition cylinder 4
27D6 Idle valve: control, closing side
27D7 Idle valve: control, opening side
27D9 DMTL heater: control
27DA Alternator (BSD)
27DB Throttle and brake pedal: not plausible together
27DC EWS 3.3 rolling code storage
27DD Coolant temperature sensor: changes too fast
27DE Coolant temperature sensor: signal
27DF Coolant temperature sensor: signal does not change
27E0 Crankshaft sensor: segment time
27E2 Knock sensor 1
27E3 Knock sensor 2
27EB CAN message EGS 2 from the gearbox missing
27EC CAN message EGS 1 from the gearbox missing
27F2 Fuel level: not plausible
27F7 Pedal sensor signal 1
27F8 Pedal sensor signal 2
27F9 Automatic start: control
27FB Controlled air flap: control
2800 CAN message 2 from the instrument cluster missing
2801 Idle speed not plausible (air leak)
2804 Cruise control: request
2805 Cruise control switch: signal
2806 Cruise control: data timeout
2807 Pedal sensor: signals do not match
2808 Pedal sensor: signal
2809 CAN message 3 from the instrument cluster missing
280B CAN message ASC 1 missing
280C CAN message ASC 3 missing
280D CAN message from the steering angle sensor missing
280E CAN message SMG 1 missing
280F CAN message ASC 4 missing
2811 Local CAN communication
2812 Oil temperature
281A CAN message TxU missing
281B CAN message from the fuel pump module missing
281C Serial data line (BSD): signal
281D Alternator (BSD): signal
281E Variable intake (DISA): control
282F PT-CAN communication
2830 DME self test: checksum
2831 DME self test: processor monitoring
283A Oil condition sensor
283F Oil pressure switch: not plausible
2869 DME self test: RAM check failed
286A DME self test: knock sensor chip
286B DME self test: output driver chip
2882 Fuel mixture bank 1
2883 Fuel mixture bank 2
2892 Misfire with low fuel level
2893 DME inside temperature
2894 Permanent DME fault
2895 Crankshaft sensor: signal
2896 Intake camshaft sensor: signal
2897 Exhaust camshaft sensor: signal
2898 O2 sensor after cat bank 1: signal
2899 O2 sensor after cat bank 2: signal
289A O2 sensor heater before cat bank 1: function
289B O2 sensor heater before cat bank 2: function
289C O2 sensor heater after cat bank 1: function
289D O2 sensor heater after cat bank 2: function
289E O2 sensor before cat bank 1
289F O2 sensor before cat bank 2
28A1 Safety monitor: cruise control
28A2 Safety monitor: air path
28A4 Safety monitor: engine speed
28A5 Safety monitor: pedal sensor
28A7 NOx sensor 1: message missing
28A8 NOx sensor 2: message missing
28AA Safety monitor: idle control
28AB Safety monitor: external torque request
28AC Safety monitor: target torque
28AD Safety monitor: actual torque
28AE Torque limit
28B1 Safety monitor: engine speed limit
28B2 Safety monitor: engine speed limit, reset
28B3 Throttle: continuous learning
28B4 Sport button
28B5 Sound flap: signal
28B6 Intake VANOS bank 1: mechanical
28B8 Exhaust VANOS bank 1: mechanical
28BA Intake VANOS bank 1: moves too slowly
28BC Exhaust VANOS bank 1: moves too slowly
28BD Intake camshaft: lock position
28BE Exhaust camshaft: lock position
28BF NOx sensor 1
28C0 NOx sensor 2
28C1 O2 sensor before cat bank 1
28C2 O2 sensor before cat bank 2
28C3 O2 sensor heater before cat bank 1: function
28C4 O2 sensor heater before cat bank 2: function
28C5 O2 sensor after cat bank 1: system check
28C6 O2 sensor after cat bank 2: system check
28CA Ozone conversion too low
28CB Ozone sensor 2
28CC Ozone sensor 1
28CF Fuel pump: emergency cut-off
28D0 Fuel pump
28DD Air mass system
28E6 O2 sensor chip bank 1: self test
28E7 O2 sensor chip bank 2: self test
28E8 O2 sensors bank 1: trim control
28E9 O2 sensors bank 2: trim control
28EA O2 sensor after cat bank 1: signal
28EB O2 sensor after cat bank 2: signal
28EC O2 sensor after cat bank 1: signal at full load
28ED O2 sensor after cat bank 2: signal at full load
28F0 O2 sensor after cat bank 1: system check
28F1 O2 sensor after cat bank 2: system check
28F2 O2 sensors bank 1: trim control
28F3 O2 sensors bank 2: trim control
28F4 O2 sensor before cat bank 1: cold check
28F5 O2 sensor before cat bank 2: cold check
28F6 O2 sensor after cat bank 1: cold check
28F7 O2 sensor after cat bank 2: cold check
28F9 Engine smoothness: segment time
28FA Torque during gear change
28FB Active cruise control (ACC)
28FF DME self test
2900 DME self test
293C Message check: torque request active steering
293D Message check: fuel pump module
2947 Message check: torque request ACC
2948 Message check: ARS
2949 Message check: CAS
294A Message check: torque request SMG
294B Message check: speed from DSC
294C Message check: DSC status
294D Message check: torque request gearbox
294E Message check: gearbox data
294F Message check: torque request SMG
2950 Message check: A/C
2951 Message check: temperature from instrument cluster
2952 Message check: mileage from instrument cluster
2953 Message check: instrument cluster status
2954 Message check: battery voltage from power module
2955 Message check: charge voltage from power module
2956 Message check: cruise control stalk
2957 Message check: steering angle
2958 Message check: sport button
2960 O2 sensor before cat bank 1
2961 O2 sensor before cat bank 2
2962 O2 sensor before cat bank 1: too slow
2963 O2 sensor before cat bank 2: too slow
2964 O2 sensor before cat bank 1: ceramic temperature
2965 O2 sensor before cat bank 2: ceramic temperature
2966 O2 sensor before cat bank 1: signal
2967 O2 sensor before cat bank 2: signal
296A O2 sensors before cat: swapped
296B O2 sensors after cat: swapped
2973 O2 sensor before cat bank 1: wiring
2974 O2 sensor before cat bank 2: wiring
2986 O2 sensor before cat bank 1: system check
2987 O2 sensor before cat bank 2: system check
2988 O2 sensor before cat bank 1: system check
2989 O2 sensor before cat bank 2: system check
2990 NOx sensor 1: system test
2991 NOx sensor 2: system test
2992 NOx sensor 1: system test, too slow
2993 NOx sensor 2: system test, too slow
2994 NOx sensor 1: heater power
2995 NOx sensor 2: heater power
2996 NOx sensor 1: system test, not plausible
2997 NOx sensor 2: system test, not plausible
2998 NOx sensor 1: system test
2999 NOx sensor 2: system test
299A Gearbox fault management
299B Battery sensor: signal
299C Battery sensor: function
299D Battery sensor: data transfer
299E O2 sensor after cat bank 1: signal
299F O2 sensor after cat bank 1: signal
29A0 O2 sensor after cat bank 2: signal
29A1 O2 sensor after cat bank 2: signal
29A2 O2 sensor before cat bank 2: signal
29A3 O2 sensor before cat bank 2: signal
29A4 O2 sensor heater before cat bank 1: control
29A5 O2 sensor heater before cat bank 2: control
29A6 O2 sensor before cat bank 1: signal
29A7 O2 sensor before cat bank 1: signal
29A8 Power management: network fault
29A9 Power management: battery
29AB Torque request over CAN
29AE Fuel cap
29AF Ignition signal (terminal 15) check
29B5 Secondary air system
29B6 Cylinder cut-off
2AD8 EAC sensor: monitoring
2AD9 EAC sensor: coding
2ADA EAC sensor: electrical fault
2ADC EAC sensor: communication
2DC6 Fuel level: not plausible
2EFF Electric fan: self test
2F09 Intake air temperature sensor: not plausible
2F10 MS45.1X.1bt: MAP sensor
2F11 MS45.1X.1bt: torque tables do not fit together
2F12 MS45.1X.1bt: MAF sensor while it corrects the MAP sensor
2F13 MS45.1X.1bt: ethanol sensor
2F14 MS45.1X.1bt: overheat protection
2F15 MS45.1X.1bt: overboost protection
2F16 MS45.1X.1bt: lean protection
2F17 MS45.1X.1bt: second MAP sensor
2F4F Vehicle speed: not plausible
2F99 Outside temperature sensor: not plausible
2F9A Outside temperature sensor: communication
3C1D Crankshaft sensor: signal
3C1E Intake camshaft sensor: signal
3C1F Exhaust camshaft sensor: signal
3D33 Torque request over CAN
CD87 PT-CAN communication
CD8B Local CAN communication
CD94 CAN message missing: outside temperature (310)
CD95 CAN message missing: cruise control stalk (194)
CD96 CAN message missing: torque request ACC (B7)
CD97 CAN message missing: torque request active steering (B9)
CD98 CAN message missing: torque request DSC (B6)
CD99 CAN message missing: torque request gearbox (B5)
CD9A CAN message missing: torque request SMG (BD)
CD9B CAN message missing: vehicle mode (315)
CD9C CAN message missing: speed (1A0)
CD9D CAN message missing: gearbox data (BA)
CD9F CAN message missing: mileage (330)
CDA0 CAN message missing: terminal status (130)
CDA1 CAN message missing: steering angle (C4)
CDA2 CAN message missing: battery voltage (3B4)
CDA3 CAN message missing: charge voltage (334)
CDA4 CAN message missing: ARS status (1AC)
CDA5 CAN message missing: DSC status (19E)
CDA6 CAN message missing: fuel pump module status (335)
CDA7 CAN message missing: reverse gear (3B0)
CDA8 CAN message missing: instrument cluster status (1B4)
CDA9 CAN message missing: A/C status (1B5)");

        //Conditions stored with a fault, numbers from the SGBD table FUMWELTTEXTE
        public static readonly Dictionary<int, string> Conditions = Parse(@"
4102 Fuel system status bank 1
4103 Fuel system status bank 2
4104 Calculated load
4105 Coolant temperature
4106 Short term trim bank 1
4107 Long term trim bank 1
4108 Short term trim bank 2
4109 Long term trim bank 2
410A Fuel pressure
410B Manifold pressure
410C Engine speed
410D Vehicle speed
410E Ignition angle cylinder 1
410F Intake air temperature
4110 Air flow
4111 Engine speed
4112 Air mass
4113 Relative load
4114 Pedal position
4115 Injection time cylinder 1
4116 Lambda correction bank 1
4117 Lambda correction bank 2
4118 Air mass
4119 Target idle speed
411A Intake camshaft
411B Intake camshaft target
411C Exhaust camshaft
411D Exhaust camshaft target
411E Intake air temperature
411F Engine temperature
4120 Radiator outlet temperature
4121 DME inside temperature
4122 Oil temperature
4123 Engine off time
4124 Outside temperature
4125 Ignition angle cylinder 1
4126 Throttle sensor 1
4127 O2 heater before cat 1
4128 O2 heater before cat 2
4129 O2 heater after cat 1
412A O2 heater after cat 2
412B Torque request over CAN
412C Temperature after cat 1
412D Temperature after cat 2
412E Last intake camshaft position before stop
412F Last exhaust camshaft position before stop
4132 Engine state
4133 Manifold pressure per segment
4134 Ambient pressure
4135 Secondary air mass
4136 Engine speed change
4138 Tank venting state
4139 Throttle limp home state
413A Secondary air state
413B Fuel level
413C Voltage terminal 87
413F Throttle target
4143 Pedal sensor 1 supply
4144 Air mass meter supply
4145 O2 sensor voltage before cat 1
4146 Pedal sensor 1 voltage
4147 Pedal sensor 2 voltage
4148 O2 sensor voltage before cat 2
4149 O2 sensor voltage after cat 1
414A Voltage terminal 15
414B O2 sensor voltage after cat 2
414C Throttle sensor 2 voltage
414D Tank vent flow target
414E Throttle sensor 1 voltage
414F Air mass meter voltage
4150 Engine temperature sensor voltage
4151 Intake air temperature sensor voltage
4153 Voltage terminal 87 raw
4154 Pedal sensor 2 supply
4155 Fuel correction average bank 1
4156 Fuel correction average bank 2
4158 Throttle position
4169 Oil temperature sensor voltage
416A Battery voltage
416F Manifold pressure sensor voltage
4170 Ambient pressure sensor voltage
4171 Lambda target bank 1
4172 Engine torque loss
4173 Lambda target bank 2
417A Cruise control state
417B Brake state
417C DME state
4181 Gear
4182 Engine temperature at start
4183 Knock voltage cylinder 1
4184 Knock voltage cylinder 5
4185 Knock voltage cylinder 3
4186 Knock voltage cylinder 6
4187 Knock voltage cylinder 2
4188 Knock voltage cylinder 4
4189 Lambda bank 1
418A Lambda bank 2
418B Time since start
41A3 Misfires cylinder 1
41A4 Misfires cylinder 5
41A7 Idle valve duty cycle
41A8 Engine off time
41A9 Misfires cylinder 3
41AA Misfires cylinder 6
41AD Pedal sensor 1
41AE Pedal sensor 2
41B0 Throttle learning step
41B1 Spark duration cylinder 1
41B2 Spark duration cylinder 5
41B3 Spark duration cylinder 3
41B4 Spark duration cylinder 6
41B5 Spark duration cylinder 2
41B6 Spark duration cylinder 4
41B8 Engine speed (monitor)
41B9 Pedal position (monitor)
41BC Air mass (monitor)
41C6 Throttle angle (monitor)
41CE Coolant temperature (monitor)
41CF Target torque (monitor)
41D0 Actual torque (monitor)
41F4 Last engine speed before the crankshaft fault
41FD Misfires cylinder 2
41FE Misfires cylinder 4");

        //States from the SGBD tables STATE_ENG, ECU_STATE, LAMBDASTATUS, STATE_GEAR and STATE_ETC_LIH
        public static readonly Dictionary<string, string> States = new Dictionary<string, string>
        {
            { "0 ES - Motor steht", "engine off" },
            { "1 ST - Motor startet", "cranking" },
            { "2 IS - Motor im Leerlauf", "idle" },
            { "3 PL - Motor in Teillast", "part load" },
            { "4 PU - Motor im Schubbetrieb", "overrun" },
            { "5 PUC - Motor im Schubbetrieb mit Einspritzabschaltung", "overrun with fuel cut" },
            { "0 Motor angehalten", "engine off" },
            { "1 Motor läuft", "engine running" },
            { "2 Sychronisiert und Zündung ein", "synchronised, ignition on" },
            { "3 Sychronisiert und Zündung aus", "synchronised, ignition off" },
            { "4 Motor in Nachlauf Phase und Zündung aus", "shutting down" },
            { "5 Motor blockiert und Zündung ein", "engine blocked, ignition on" },
            { "1 Regelung AUS, Einschaltbedingung noch nicht erfuellt", "open loop, not ready yet" },
            { "2 Regelung EIN", "closed loop" },
            { "3 Regelung AUS wegen Fahrbedingung", "open loop, driving condition" },
            { "4 Regelung AUS wegen erkanntem Fehler", "open loop, fault" },
            { "5 Regelung EIN mit Einschraenkung (Sensor Fehler)", "closed loop, O2 sensor fault" },
            { "0 Neutral oder Park/Neutral", "neutral" },
            { "1. Gang", "1" }, { "2. Gang", "2" }, { "3. Gang", "3" }, { "4. Gang", "4" }, { "5. Gang", "5" }, { "6. Gang", "6" },
            { "R  Rückwärtsgang", "reverse" },
            { "0 Drosselklappe kein Notlauf", "no limp home" },
        };

        private static Dictionary<int, string> Parse(string lines)
        {
            Dictionary<int, string> table = new Dictionary<int, string>();
            foreach (string line in lines.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                table.Add(int.Parse(line.Substring(0, 4), NumberStyles.HexNumber), line.Substring(5));
            return table;
        }
    }
}
