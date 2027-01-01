"""The compact Engawa street set, with steel, enamel, and timber at native size."""
from materials import (Pixels, edging, worktop, screw, CEDAR, TEAL, STEEL,
                       CREAM, RED, GOLD, BLUE, INK)
from streets import bench, vending, postbox


def lamp():
    p=Pixels((26,81),32)
    p.oval(2,74,20,6,'#2836464a')
    edging(p,6,71,12,9,STEEL)
    edging(p,10,24,4,49,STEEL)
    p.box(10,28,1,39,STEEL[3])
    p.line([(12,28),(12,15),(16,10),(21,10)],STEEL[0],4)
    p.line([(11,28),(11,16),(16,9),(21,9)],STEEL[3])
    edging(p,13,10,13,7,STEEL)
    p.oval(13,14,12,6,GOLD[3])
    p.oval(15,15,8,3,CREAM[4])
    p.box(9,60,5,7,STEEL[1])
    screw(p,10,62)
    return p.im


def bus_stop():
    p=Pixels((28,57),51)
    p.oval(6,51,16,5,'#2836464a')
    edging(p,12,13,4,42,STEEL)
    p.oval(4,1,20,20,TEAL[0])
    p.oval(5,2,18,18,TEAL[2])
    p.oval(7,4,14,14,CREAM[4])
    p.frame(9,8,10,7,TEAL)
    p.box(11,9,2,2,CREAM[4])
    p.box(14,9,3,2,CREAM[4])
    p.box(11,15,2,1,TEAL[0])
    p.box(16,15,2,1,TEAL[0])
    edging(p,7,23,14,16,STEEL)
    p.box(9,25,10,11,CREAM[4])
    for y in (26,29,32):
        p.box(10,y,7,1,TEAL[1])
    p.box(13,43,2,4,GOLD[3])
    return p.im


def shelter():
    w,h=102,77
    p=Pixels((w,h),19)
    p.oval(6,66,89,10,'#2836464a')
    p.poly([(7,15),(18,8),(95,8),(95,65),(7,68)],'#a6bec151')
    p.line([(8,20),(30,12),(86,12)],'#edf4dc82')
    p.line([(30,22),(48,14),(61,14)],'#edf4dc70')
    for x in (8,45,89):
        edging(p,x,14,5,56,TEAL)
        p.box(x+1,31,1,36,TEAL[3])
        p.box(x-1,69,7,3,STEEL[0])
    p.line([(8,62),(92,61)],TEAL[1],2)
    for x in (23,71):
        edging(p,x,50,6,15,STEEL)
    edging(p,17,41,64,8,CEDAR,'wood')
    worktop(p,16,48,66,6,CEDAR)
    p.box(21,53,56,1,CEDAR[4])
    for x in (24,53,73):
        screw(p,x,52,CEDAR)
    edging(p,72,22,14,18,STEEL)
    p.box(75,24,8,11,CREAM[4])
    for y in range(25,34,3):
        p.box(76,y,6,1,TEAL[3])
    p.poly([(0,12),(15,1),(92,1),(101,11),(101,18),(0,18)],TEAL[0])
    p.poly([(3,11),(16,2),(91,2),(98,11)],TEAL[2])
    p.line([(4,10),(16,2),(90,2)],TEAL[4])
    for x in range(17,91,6):
        p.line([(x,3),(x-4,10)],TEAL[1])
    p.box(1,13,99,2,TEAL[3])
    p.box(4,16,94,1,STEEL[4])
    return p.im


def bicycle():
    p=Pixels((64,48),17)
    p.oval(4,40,55,7,'#28364648')
    for x in (4,41):
        p.oval(x,25,20,20,INK)
        p.oval(x+2,27,16,16,STEEL[3])
        p.oval(x+3,28,14,14,(0,0,0,0))
        for u,v in ((3,4),(9,3),(16,5),(4,15),(9,17),(16,14)):
            p.line([(x+10,35),(x+u,25+v)],STEEL[2])
        p.oval(x+8,33,4,4,STEEL[4])
        p.line([(x+1,31),(x+4,27),(x+9,26)],RED[3])
    p.line([(14,35),(26,21),(33,34),(14,35),(32,34),(44,21),(51,35)],TEAL[0],4)
    p.line([(14,34),(26,20),(33,33),(44,20),(50,33)],TEAL[3],2)
    p.line([(33,33),(27,16)],TEAL[2],2)
    p.oval(21,14,13,5,INK)
    p.box(23,14,8,1,CREAM[2])
    p.line([(44,21),(41,12),(47,9),(51,10)],STEEL[0],3)
    p.line([(44,21),(41,12),(47,9),(50,9)],STEEL[4])
    edging(p,44,12,15,10,STEEL)
    for x in range(45,57,3):
        p.box(x,15,1,5,STEEL[0])
    p.oval(30,30,7,7,STEEL[1])
    p.box(33,32,2,3,STEEL[4])
    p.line([(35,38),(39,46)],STEEL[2],2)
    p.box(31,38,5,1,INK)
    p.box(4,24,5,2,RED[3])
    return p.im


def noticeboard():
    p=Pixels((56,57),24)
    p.oval(7,51,44,5,'#2836464a')
    for x in (5,46):
        edging(p,x,9,5,45,CEDAR,'wood')
    edging(p,2,10,52,32,CEDAR,'wood')
    edging(p,6,14,44,24,TEAL)
    for x,y,w,h in ((11,17,9,13),(24,19,10,14),(37,16,8,12)):
        p.poly([(x,y),(x+w,y),(x+w-1,y+h),(x,y+h-1)],CREAM[3])
        p.box(x+2,y,3,1,CREAM[4])
        p.box(x+3,y+3,4,1,RED[2])
        for v in range(y+6,y+h-2,2):
            p.box(x+2,v,w-5,1,CREAM[1])
        p.box(x+w//2,y-1,1,2,STEEL[2])
    worktop(p,0,1,56,9,TEAL)
    return p.im
