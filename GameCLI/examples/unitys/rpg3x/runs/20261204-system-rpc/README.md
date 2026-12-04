# System protocol lifetime acceptance

The temporary Editor probe exercises real GamePlugin overrides and XNetRpc, in EditMode only. Marker: Library/SystemProtocolProbe.request. Output: lifecycle.txt. Final result PASS ALL.

Coverage: receiver registration before Active; generic and Type dispatch through XEventDispatcher; repeated Load does not install/register twice; Unload immediately unregisters and defers dictionary removal; repeated Unload cleanup once; premature reload rejected until Update; fresh reload after Update; Install false, Active false and Active exception cleanup; UnloadAll unregisters/uninstalls; teardown failure is reported while remaining modules are cleaned; removal queue does not delete subsequent loads.

The first fixture attempted Startup with no outgoing protocol declaration and failed registration because ProbeReply had no protocol hash mapping. The fixture was corrected to supply ProtocolProbeSender with RpcClientCallServer; no product behavior was weakened to accommodate it. The final fixture is archived as SystemProtocolProbe.cs.txt. The integrating agent separately runs Home UI regression and removes temporary Editor assets.

The later safe-unregister adjustment uses existing protocol-map lookup to skip missing names/hashes during incomplete registration cleanup. Full partial-registration fault injection is not included in this fixture; final compiled code and existing runtime tests remain separate evidence.
