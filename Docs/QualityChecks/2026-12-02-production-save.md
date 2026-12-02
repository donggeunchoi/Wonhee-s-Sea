# 2026-12-02-production-save

원본 파일 `Docs/QualityChecks/2026-12-02-production-save.txt`

원본 SHA256 `12AB241B7FB036FA8CAA6A607B1D3A930994BBB0D898F6ECCFD53D4D2068A82F`

```text
# Seed
Console ErrorPause before test: True
PASS Existing guest still accessible without deleting local credentials
PASS SDK user identity available
PASS Protected dedicated QA credentials supplied
PASS Dedicated QA custom login succeeded
PASS SDK user identity available
PASS Test writes are isolated from original guest account
PASS Real game data loaded for dedicated test account
PASS Real chart input prepared before craft start
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS Actual save acknowledgment succeeded
PASS Read production and collection directly from real server
PASS Real server matches acknowledged production snapshot
PASS Actual production starts
PASS Start consumes exactly one batch of material
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS Actual save acknowledgment succeeded
PASS Read production and collection directly from real server
PASS Real server matches acknowledged production snapshot
PASS Actual production advances partially
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS Actual save acknowledgment succeeded
PASS Read production and collection directly from real server
PASS Real server matches acknowledged production snapshot
PASS Production progresses while last checkpoint remains acknowledged
PASS Real rejected transaction unlocks save and queues retry
PASS Rejected save cannot mark new snapshot acknowledged
PASS Read production and collection directly from real server
PASS Rejected transaction leaves prior server state intact
PASS Save failure preserves latest in-memory production progress
PASS Actual save acknowledgment succeeded
PASS Read production and collection directly from real server
PASS Real server matches acknowledged production snapshot
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS No runtime exception in production save stage
PASS SDK user identity available
PASS Original guest account remains accessible and authentication restored
# ReconnectBefore
Console ErrorPause before test: True
PASS Protected dedicated QA credentials supplied
PASS Dedicated QA custom login succeeded
PASS SDK user identity available
PASS Test writes are isolated from original guest account
PASS Real game data loaded for dedicated test account
PASS Same real recipe stand across new process
PASS New process login restored exact input output timer and collection
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS Reconnect alone does not complete or duplicate a craft
PASS Zero elapsed reconnect preserves all quantities
PASS Mid-craft state available for boundary test
PASS Advance to just before completion without producing
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS Actual save acknowledgment succeeded
PASS Read production and collection directly from real server
PASS Real server matches acknowledged production snapshot
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS No runtime exception in production save stage
PASS SDK user identity available
PASS Original guest account remains accessible and authentication restored
# ReconnectAfter
Console ErrorPause before test: True
PASS Protected dedicated QA credentials supplied
PASS Dedicated QA custom login succeeded
PASS SDK user identity available
PASS Test writes are isolated from original guest account
PASS Real game data loaded for dedicated test account
PASS Same real recipe stand across new process
PASS New process login restored exact input output timer and collection
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS Reconnect alone does not complete or duplicate a craft
PASS Zero elapsed reconnect preserves all quantities
PASS Restored near-complete craft finishes once
PASS Auto continuation reserves next batch once
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS Actual save acknowledgment succeeded
PASS Read production and collection directly from real server
PASS Real server matches acknowledged production snapshot
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS No runtime exception in production save stage
PASS SDK user identity available
PASS Original guest account remains accessible and authentication restored
# LostAck
Console ErrorPause before test: True
PASS Protected dedicated QA credentials supplied
PASS Dedicated QA custom login succeeded
PASS SDK user identity available
PASS Test writes are isolated from original guest account
PASS Real game data loaded for dedicated test account
PASS Same real recipe stand across new process
PASS New process login restored exact input output timer and collection
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS Reconnect alone does not complete or duplicate a craft
PASS Zero elapsed reconnect preserves all quantities
PASS Next actual batch completes before lost acknowledgment test
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS Read production and collection directly from real server
PASS Server committed real transaction although acknowledgment is withheld
PASS Withheld acknowledgment does not mark local snapshot saved
PASS Dropped save acknowledgment times out and queues recovery
PASS Timeout retries same absolute state once
PASS Late old acknowledgment cannot unlock or acknowledge new request
PASS Current retry acknowledgment completes recovery
PASS Read production and collection directly from real server
PASS Repeated absolute transaction does not duplicate materials output or collection
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS No runtime exception in production save stage
PASS SDK user identity available
PASS Original guest account remains accessible and authentication restored
# Complete
Console ErrorPause before test: True
PASS Protected dedicated QA credentials supplied
PASS Dedicated QA custom login succeeded
PASS SDK user identity available
PASS Test writes are isolated from original guest account
PASS Real game data loaded for dedicated test account
PASS Same real recipe stand across new process
PASS New process login restored exact input output timer and collection
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS Reconnect alone does not complete or duplicate a craft
PASS Zero elapsed reconnect preserves all quantities
PASS Last actual batch completes
PASS All three batches finish with no duplicated material or output
PASS Real rejected transaction unlocks save and queues retry
PASS Rejected save cannot mark new snapshot acknowledged
PASS Read production and collection directly from real server
PASS Rejected transaction leaves prior server state intact
PASS Save failure preserves latest in-memory production progress
PASS Actual save acknowledgment succeeded
PASS Read production and collection directly from real server
PASS Real server matches acknowledged production snapshot
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS No runtime exception in production save stage
PASS SDK user identity available
PASS Original guest account remains accessible and authentication restored
# VerifyFinal
Console ErrorPause before test: True
PASS Protected dedicated QA credentials supplied
PASS Dedicated QA custom login succeeded
PASS SDK user identity available
PASS Test writes are isolated from original guest account
PASS Real game data loaded for dedicated test account
PASS Same real recipe stand across new process
PASS New process login restored exact input output timer and collection
PASS Three craft units conserved across input work and output
PASS Production collection equals actual output count
PASS Reconnect alone does not complete or duplicate a craft
PASS Zero elapsed reconnect preserves all quantities
PASS Final completed state survives another new process
PASS Read production and collection directly from real server
PASS Final server quantities and collection match restored completed state
PASS SDK user identity available
PASS Original guest account remains accessible and authentication restored

```
